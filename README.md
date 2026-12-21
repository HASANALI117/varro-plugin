<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/banner-light.png" />
    <source media="(prefers-color-scheme: light)" srcset=".github/assets/banner-dark.png" />
    <img alt="Varro" src=".github/assets/banner-dark.png" width="420" />
  </picture>
</p>

<h3 align="center">Jellyfin 12.4 server plugin that adds Sign in with Varro.</h3>

<p align="center">
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-ffb2c6?style=flat-square&labelColor=0c0d1b" /></a>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-ccc2f5?style=flat-square&labelColor=0c0d1b" />
  <img alt="Jellyfin 12.4" src="https://img.shields.io/badge/Jellyfin-12.4-ffad36?style=flat-square&labelColor=0c0d1b" />
  <a href="https://github.com/HASANALI117/varro-site"><img alt="varro-site" src="https://img.shields.io/badge/website-varro--site-21254c?style=flat-square&labelColor=0c0d1b" /></a>
  <a href="https://github.com/HASANALI117/varro-web"><img alt="varro-web" src="https://img.shields.io/badge/web-varro--web-21254c?style=flat-square&labelColor=0c0d1b" /></a>
</p>

---

## About

Varro is a Jellyfin client. Its web app ([varro-web](https://github.com/HASANALI117/varro-web)) shows a **Sign in with Varro** button on the login screen, and this plugin turns the one-time code from the Varro website ([varro-site](https://github.com/HASANALI117/varro-site)) into a normal Jellyfin session.

The server owner and the members they invite on the website get Jellyfin accounts automatically: the owner as an administrator, members as regular users. Those accounts cannot sign in with a password. Local Jellyfin users keep signing in as usual.

---

## Build & Install

```powershell
dotnet build Jellyfin.Plugin.Varro/Jellyfin.Plugin.Varro.csproj -c Release
```

Copy `Jellyfin.Plugin.Varro/bin/Release/net10.0/Jellyfin.Plugin.Varro.dll` into `<server data>/plugins/Varro_1.0.0.0/` and restart the server. The server package built by `varro-site` (`scripts/package-server.ps1`) bundles this DLL automatically.

---

## Settings

Stored in `plugins/configurations/Jellyfin.Plugin.Varro.xml` and editable by administrators via `POST /Plugins/6f1c2a4e9b7d4c35a0e25d8b3f7a9c10/Configuration`:

| Setting | Default | Description |
| :--- | :--- | :--- |
| `SiteUrl` | `http://localhost:4000` | Base URL of the Varro website |
| `OwnerAccountId` | *(empty)* | Varro account ID of the server owner, recorded when the server is linked |
| `Accounts` | `[]` | Mapping between Varro account IDs and Jellyfin user IDs (managed automatically) |

---

## Related

- [varro-web](https://github.com/HASANALI117/varro-web): the Jellyfin web client
- [varro-site](https://github.com/HASANALI117/varro-site): website, accounts and plans

---

## License

Licensed under [GPL-3.0](LICENSE).
