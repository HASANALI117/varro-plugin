using System;
using System.Threading.Tasks;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Authentication;

namespace Jellyfin.Plugin.Varro;

/// <summary>
/// The sign-in provider of every user this plugin makes. It refuses all password sign-ins: these users have no
/// password on this server, and without it an empty password typed into the login form would let anyone in.
/// They sign in only through Sign in with Varro.
/// </summary>
public class VarroAuthenticationProvider : IAuthenticationProvider
{
    /// <inheritdoc />
    public string Name => "Varro";

    /// <inheritdoc />
    public bool IsEnabled => true;

    /// <inheritdoc />
    public Task<ProviderAuthenticationResult> Authenticate(string username, string password)
        => throw new AuthenticationException("This user signs in with Sign in with Varro.");

    /// <inheritdoc />
    public Task ChangePassword(User user, string newPassword)
        => throw new NotSupportedException("Varro users change their password on the Varro website.");
}
