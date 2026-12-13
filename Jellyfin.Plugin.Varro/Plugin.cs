using System;
using Jellyfin.Plugin.Varro.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Varro;

/// <summary>Varro Accounts: sign in to this server with a Varro account from the Varro website.</summary>
public class Plugin : BasePlugin<PluginConfiguration>
{
    /// <summary>Initializes a new instance of the <see cref="Plugin"/> class.</summary>
    /// <param name="applicationPaths">The server's paths.</param>
    /// <param name="xmlSerializer">Reads and writes the settings file.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    /// <summary>Gets the running plugin.</summary>
    public static Plugin? Instance { get; private set; }

    /// <inheritdoc />
    public override string Name => "Varro Accounts";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("6f1c2a4e-9b7d-4c35-a0e2-5d8b3f7a9c10");

    /// <inheritdoc />
    public override string Description => "Sign in with a Varro account from the Varro website.";
}
