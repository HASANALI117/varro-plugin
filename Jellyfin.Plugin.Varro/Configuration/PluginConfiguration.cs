using System;
using System.Collections.Generic;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Varro.Configuration;

/// <summary>The plugin's settings, kept by Jellyfin in plugins/configurations/Jellyfin.Plugin.Varro.xml.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets the Varro website that holds the accounts.</summary>
    public string SiteUrl { get; set; } = "http://localhost:4000";

    /// <summary>
    /// Gets or sets the Varro account this server was linked to by one of its administrators (Dashboard › Varro account).
    /// Sign in with Varro works only while the website agrees: anyone can link any server Id to their account there.
    /// </summary>
    public string OwnerAccountId { get; set; } = string.Empty;

    /// <summary>Gets or sets which Jellyfin user belongs to which Varro account. Users are never matched by name.</summary>
    public List<AccountLink> Accounts { get; set; } = new();
}

/// <summary>One Varro account and the Jellyfin user made for it.</summary>
public class AccountLink
{
    /// <summary>Gets or sets the Varro account's user Id on the website.</summary>
    public string VarroUserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the Jellyfin user's Id.</summary>
    public Guid JellyfinUserId { get; set; }
}
