using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Varro.Configuration;
using MediaBrowser.Common.Net;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Authentication;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Varro.Api;

/// <summary>Sign in with Varro: turns a one-time code from the Varro website into a Jellyfin session.</summary>
[ApiController]
[Route("Varro")]
public partial class VarroController : ControllerBase
{
    private static readonly SemaphoreSlim AccountsLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IUserManager _userManager;
    private readonly ISessionManager _sessionManager;
    private readonly IServerApplicationHost _appHost;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly INetworkManager _networkManager;
    private readonly ILogger<VarroController> _logger;

    /// <summary>Initializes a new instance of the <see cref="VarroController"/> class.</summary>
    /// <param name="userManager">The server's users.</param>
    /// <param name="sessionManager">Starts the session.</param>
    /// <param name="appHost">Gives this server's Id.</param>
    /// <param name="httpClientFactory">Calls the Varro website.</param>
    /// <param name="networkManager">Tells local from remote addresses.</param>
    /// <param name="logger">The log.</param>
    public VarroController(
        IUserManager userManager,
        ISessionManager sessionManager,
        IServerApplicationHost appHost,
        IHttpClientFactory httpClientFactory,
        INetworkManager networkManager,
        ILogger<VarroController> logger)
    {
        _userManager = userManager;
        _sessionManager = sessionManager;
        _appHost = appHost;
        _httpClientFactory = httpClientFactory;
        _networkManager = networkManager;
        _logger = logger;
    }

    /// <summary>Signs in with a code from the Varro website's sign-in page.</summary>
    /// <param name="request">The code and the device signing in.</param>
    /// <returns>The same result as Jellyfin's own password sign-in.</returns>
    [HttpPost("SignIn")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AuthenticationResult>> SignIn([FromBody, Required] SignInRequest request)
    {
        var plugin = Plugin.Instance ?? throw new InvalidOperationException("The Varro plugin is not loaded");

        // 1. Who the code belongs to, as the website sees it; it also checks they may use this server
        Account? account;
        try
        {
            using var http = _httpClientFactory.CreateClient(NamedClient.Default);
            http.Timeout = TimeSpan.FromSeconds(10);
            var url = $"{plugin.Configuration.SiteUrl.TrimEnd('/')}/api/servers/{Uri.EscapeDataString(_appHost.SystemId)}/sign-in";
            // Sent whole, with its length: some servers do not take a request body in chunks
            using var body = new StringContent(JsonSerializer.Serialize(new { code = request.Code }, JsonOptions), Encoding.UTF8, "application/json");
            using var res = await http.PostAsync(url, body).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode)
            {
                var refusal = await ReadError(res).ConfigureAwait(false);
                _logger.LogInformation("The Varro website refused a sign-in code: {Status} {Error}", (int)res.StatusCode, refusal);
                return Unauthorized(new { error = refusal ?? "The Varro website did not accept this sign-in." });
            }

            account = await res.Content.ReadFromJsonAsync<Account>(JsonOptions).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(e, "Could not reach the Varro website at {SiteUrl}", plugin.Configuration.SiteUrl);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "Could not reach the Varro website. Try again." });
        }

        if (account is null || string.IsNullOrEmpty(account.UserId))
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The Varro website sent an unexpected answer." });
        }

        // 2. Their Jellyfin user, found by account Id (never by name) and made on first sign-in
        var user = await UserFor(plugin, account).ConfigureAwait(false);

        // 3. Owner = administrator, invitees = regular users; only Sign in with Varro can sign them in
        user.AuthenticationProviderId = typeof(VarroAuthenticationProvider).FullName!;
        user.SetPermission(PermissionKind.IsAdministrator, account.Role == "owner");
        await _userManager.UpdateUserAsync(user).ConfigureAwait(false);

        // 4. The checks Jellyfin's password sign-in makes, which direct sign-in skips
        var remote = HttpContext.Connection.RemoteIpAddress;
        if (user.HasPermission(PermissionKind.IsDisabled))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "Your user on this server is disabled. Ask the owner." });
        }

        if (!user.HasPermission(PermissionKind.EnableRemoteAccess) && remote is not null && !_networkManager.IsInLocalNetwork(remote))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "Your user may only sign in from the server's home network." });
        }

        // 5. A session, as if they had typed a password
        AuthenticationResult result;
        try
        {
            result = await _sessionManager.AuthenticateDirect(new AuthenticationRequest
            {
                UserId = user.Id,
                Username = user.Username,
                App = request.App,
                AppVersion = request.AppVersion,
                DeviceId = request.DeviceId,
                DeviceName = request.DeviceName,
                RemoteEndPoint = remote?.ToString() ?? string.Empty,
            }).ConfigureAwait(false);
        }
        catch (Exception e) when (e is SecurityException or AuthenticationException)
        {
            // Device not allowed, or too many sessions
            return StatusCode(StatusCodes.Status403Forbidden, new { error = e.Message });
        }

        _logger.LogInformation("{User} signed in with Varro as {Role}", user.Username, account.Role);
        return result;
    }

    private async Task<User> UserFor(Plugin plugin, Account account)
    {
        await AccountsLock.WaitAsync().ConfigureAwait(false);
        try
        {
            var accounts = plugin.Configuration.Accounts;
            var link = accounts.FirstOrDefault(a => a.VarroUserId == account.UserId);
            var user = link is null ? null : _userManager.GetUserById(link.JellyfinUserId);
            if (user is not null)
            {
                return user;
            }

            // First sign-in, or an admin deleted their Jellyfin user: make one named after the account
            user = await _userManager.CreateUserAsync(FreeName(account.Name)).ConfigureAwait(false);
            // Not on the login page's user tiles: a password would never work for them
            user.SetPermission(PermissionKind.IsHidden, true);
            await _userManager.UpdateUserAsync(user).ConfigureAwait(false);
            accounts.RemoveAll(a => a.VarroUserId == account.UserId);
            accounts.Add(new AccountLink { VarroUserId = account.UserId, JellyfinUserId = user.Id });
            plugin.SaveConfiguration();
            return user;
        }
        finally
        {
            AccountsLock.Release();
        }
    }

    /// <summary>The account's name in the characters Jellyfin allows, with " 2", " 3"... if that name is taken.</summary>
    private string FreeName(string name)
    {
        var clean = NotAllowed().Replace(name, string.Empty).Trim();
        if (clean.Length == 0 || clean == "." || clean == "..")
        {
            clean = "Varro user";
        }

        var candidate = clean;
        for (var i = 2; _userManager.GetUserByName(candidate) is not null; i++)
        {
            candidate = $"{clean} {i}";
        }

        return candidate;
    }

    private static async Task<string?> ReadError(HttpResponseMessage res)
    {
        try
        {
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync().ConfigureAwait(false)).ConfigureAwait(false);
            return doc.RootElement.TryGetProperty("error", out var error) ? error.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Everything outside Jellyfin's username rule (letters, digits, space and -'._@+).</summary>
    [GeneratedRegex(@"[^\w\ \-'._@+]")]
    private static partial Regex NotAllowed();

    /// <summary>The account the website found for a code.</summary>
    private sealed class Account
    {
        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;
    }
}

/// <summary>A Sign in with Varro request: the code, and the device details Jellyfin keeps with a session.</summary>
public class SignInRequest
{
    /// <summary>Gets or sets the one-time code from the Varro website.</summary>
    [Required]
    [StringLength(200)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Gets or sets the app's name.</summary>
    [Required]
    [StringLength(200)]
    public string App { get; set; } = string.Empty;

    /// <summary>Gets or sets the app's version.</summary>
    [Required]
    [StringLength(100)]
    public string AppVersion { get; set; } = string.Empty;

    /// <summary>Gets or sets the device's Id.</summary>
    [Required]
    [StringLength(300)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>Gets or sets the device's name.</summary>
    [Required]
    [StringLength(200)]
    public string DeviceName { get; set; } = string.Empty;
}
