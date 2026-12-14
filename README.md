<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/banner-light.png" />
    <source media="(prefers-color-scheme: light)" srcset=".github/assets/banner-dark.png" />
    <img alt="Varro" src=".github/assets/banner-dark.png" width="420" />
  </picture>
</p>

<h3 align="center">Varro Accounts authentication plugin for Jellyfin 12.4.</h3>

<p align="center">
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-ffb2c6?style=flat-square&labelColor=0c0d1b" /></a>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-ccc2f5?style=flat-square&labelColor=0c0d1b" />
  <img alt="Jellyfin 12.4" src="https://img.shields.io/badge/Jellyfin-12.4-ffad36?style=flat-square&labelColor=0c0d1b" />
  <a href="https://github.com/HASANALI117/varro-site"><img alt="varro-site" src="https://img.shields.io/badge/website-varro--site-21254c?style=flat-square&labelColor=0c0d1b" /></a>
  <a href="https://github.com/HASANALI117/varro-web"><img alt="varro-web" src="https://img.shields.io/badge/web-varro--web-21254c?style=flat-square&labelColor=0c0d1b" /></a>
</p>

<p align="center">
  <a href="#how-it-works">How It Works</a> &nbsp;&middot;&nbsp;
  <a href="#ecosystem">Ecosystem</a> &nbsp;&middot;&nbsp;
  <a href="#endpoints--errors">Endpoints</a> &nbsp;&middot;&nbsp;
  <a href="#settings">Settings</a> &nbsp;&middot;&nbsp;
  <a href="#build--install">Build &amp; Install</a> &nbsp;&middot;&nbsp;
  <a href="#license">License</a>
</p>

---

## How It Works

The Varro app ([`varro-web`](https://github.com/HASANALI117/varro-web)) adds a **Sign in with Varro** button to the login screen; this plugin turns the one-time authorization code issued by [`varro-site`](https://github.com/HASANALI117/varro-site) into a standard Jellyfin session.

### 1. Server Linking *(once, by a server administrator)*

From **Dashboard &rsaquo; Varro account**, the administrator claims a 4-character link PIN on `varro-site`. Once claimed, the app calls `POST /Varro/Owner {PinId}` (administrators only). The plugin verifies with the website that the PIN linked this server and records that account as the server owner so another account cannot claim admin access to this server ID.

### 2. Sign in with Varro

1. The app sends the browser to `SITE/authorize?server=<server Id>&state=<random>`.
2. The website confirms the account is the server's owner or an invited member, then redirects back with `?varro_code=...&varro_state=...`.
3. The app posts the code to `POST /Varro/SignIn {Code, App, AppVersion, DeviceId, DeviceName}`.
4. The plugin redeems the code at `SITE/api/servers/<server Id>/sign-in`, verifying that `ownerId` matches the recorded owner.
5. It finds the Jellyfin user mapped to that Varro account ID (never by username) or creates one named after the account (` 2`, ` 3`, ... if taken). The recorded owner is granted administrator rights and invitees are regular users; ownership transfers automatically demote the previous owner.
6. It enforces disabled-user, remote-access, device, and session-limit checks, then starts the session and returns the same payload as `/Users/AuthenticateByName`.

> **Security:** Users provisioned by the plugin use the `Varro` authentication provider, which rejects all password sign-ins (including empty passwords) and hides them from the login page's user tiles. Local Jellyfin users continue signing in with their passwords as usual.

---

## Ecosystem

Varro is split across three repositories that work together on top of a standard Jellyfin `12.4` server:

| Repository | Role |
| :--- | :--- |
| **[`varro-plugin`](https://github.com/HASANALI117/varro-plugin)** *(this repo)* | Jellyfin `12.4` server plugin that redeems Sign in with Varro codes into server sessions. |
| **[`varro-web`](https://github.com/HASANALI117/varro-web)** | The web client served by Jellyfin (`--webdir dist`). |
| **[`varro-site`](https://github.com/HASANALI117/varro-site)** | Website, accounts, plans, server PIN linking, and Sign in with Varro authorization. |

---

## Endpoints & Errors

| Endpoint | Auth | Purpose |
| :--- | :--- | :--- |
| `POST /Varro/Owner` | Administrator | Records the linked Varro owner from a claimed `{PinId}`. |
| `POST /Varro/SignIn` | Anonymous | Redeems `{Code, App, AppVersion, DeviceId, DeviceName}` for a Jellyfin session. |

| Status | Meaning |
| :--- | :--- |
| `400` | Bad request or unclaimed/mismatched link PIN |
| `401` | Website rejected the sign-in code or the server owner does not match |
| `403` | User is disabled, blocked from remote access, disallowed on the device, or at the session limit |
| `502` | Could not reach the Varro website |

---

## Settings

Stored in `plugins/configurations/Jellyfin.Plugin.Varro.xml` and editable by administrators via `POST /Plugins/6f1c2a4e9b7d4c35a0e25d8b3f7a9c10/Configuration`:

| Setting | Default | Description |
| :--- | :--- | :--- |
| `SiteUrl` | `http://localhost:4000` | Base URL of the Varro website |
| `OwnerAccountId` | *(empty)* | Varro account ID recorded by `POST /Varro/Owner` |
| `Accounts` | `[]` | Mapping between Varro account IDs and Jellyfin user IDs (managed automatically) |

---

## Build & Install

```powershell
dotnet build Jellyfin.Plugin.Varro/Jellyfin.Plugin.Varro.csproj -c Release
```

Copy `Jellyfin.Plugin.Varro/bin/Release/net10.0/Jellyfin.Plugin.Varro.dll` into `<server data>/plugins/Varro_1.0.0.0/` and restart the server. The server package built by `varro-site` (`scripts/package-server.ps1`) bundles this DLL automatically.

---

## License

Licensed under [GPL-3.0](LICENSE).
