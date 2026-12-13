# Varro Accounts (Jellyfin plugin)

Sign in to a Varro server (Jellyfin 12.4) with a Varro account from the Varro website
([`varro-site`](https://github.com/HASANALI117/varro-site)). The Varro app
([`varro-web`](https://github.com/HASANALI117/varro-web)) shows a **Sign in with Varro** button; this plugin turns the one-time code the
website hands back into a normal Jellyfin session.

## How it works

Linking (once, by a Jellyfin administrator): Dashboard › Varro account shows a PIN; once it is claimed on the
website, the app calls `POST /Varro/Owner {PinId}` (administrators only). The plugin asks the website who
claimed that PIN, checks it was for this server, and records that account as the owner. Without this, anyone
could link this server's public Id to their own account on the website and sign in as its administrator.

Signing in:

1. The app sends the browser to `SITE/authorize?server=<server Id>&state=<random>`.
2. The website checks the account is the server's owner or someone they invited, then returns to the app
   with `?varro_code=...&varro_state=...`.
3. The app posts the code to this plugin: `POST /Varro/SignIn {Code, App, AppVersion, DeviceId, DeviceName}`
   (no sign-in needed).
4. The plugin redeems the code at `SITE/api/servers/<server Id>/sign-in`, which answers
   `{userId, name, email, role, ownerId}`. If `ownerId` is not the recorded owner, it refuses (401) until an
   administrator links the server again.
5. It finds the Jellyfin user linked to that Varro account (by account Id, never by name), or creates one
   named after the account (" 2", " 3"... if the name is taken). The recorded owner is an administrator,
   invitees are not; this is updated on every sign-in, and a new owner takes it from the old one.
6. It refuses disabled users and users without remote access who sign in from outside the home network,
   like Jellyfin's own sign-in, then starts the session and answers exactly like `/Users/AuthenticateByName`.

Users the plugin creates use the `Varro` sign-in provider, which refuses every password, so they cannot be
signed in with the login form (not even with an empty password). They are hidden from the login page's user
tiles. Local Jellyfin users such as the first administrator keep signing in with their password.

Errors: `400` bad request, `401` the website refused the code (its message is passed on) or the owner does
not match, `403` the user is disabled, remote-blocked, not allowed on the device or at the session limit, `502` the website could not be
reached.

## Settings

Stored in `plugins/configurations/Jellyfin.Plugin.Varro.xml`; change them with
`POST /Plugins/6f1c2a4e9b7d4c35a0e25d8b3f7a9c10/Configuration` as an administrator.

- `SiteUrl`: the Varro website, default `http://localhost:4000`.
- `OwnerAccountId`: the Varro account an administrator linked this server to. Set by `POST /Varro/Owner`.
- `Accounts`: which Jellyfin user belongs to which Varro account. Filled in by the plugin.

## Build and install

```powershell
dotnet build Jellyfin.Plugin.Varro/Jellyfin.Plugin.Varro.csproj -c Release
```

Copy `Jellyfin.Plugin.Varro/bin/Release/net10.0/Jellyfin.Plugin.Varro.dll` to
`<server data>/plugins/Varro_1.0.0.0/` and restart the server. The server package built by `varro-site` (`scripts/package-server.ps1`) includes it.

## License

[GPL-3.0](LICENSE).
