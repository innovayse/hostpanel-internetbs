# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel registrar plugin for Internet.bs, published by Innovayse. The plugin contract is the
`Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin deliberately,
with a `CHANGELOG.md` entry, and move `minHostVersion` with it (see the manifest below).

## Layout

```
src/Innovayse.Hostpanel.Plugins.InternetBs/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types, with no HTTP: names, the connection, replies, DNS names,
                               contacts, the failures and the exceptions
    Enums/                     the enums, with explicit values
  Application/                 the entry point (InternetBsRegistrarPlugin) and the operations it hands the work to
    Interfaces/                ports: the calls the plugin makes to Internet.bs, as IInternetBsApi
  Infrastructure/              everything that touches the outside world
    Configuration/             command paths and parameter names
    Mapping/                   Internet.bs answers to Domain types, and request parameters from them
tests/Innovayse.Hostpanel.Plugins.InternetBs.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the
host creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `internetbs`: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Registrar`. `capabilities` lists `registrarOperations` and
  `registrarEmailForwarding` and nothing else. Internet.bs has no WHOIS lookup command and no switch that turns its DNS
  hosting on or off, so `IRegistrarWhoisPlugin` and `IRegistrarDnsManagementPlugin` are not implemented (see the README).
- `minHostVersion` is the first host release that ships the pinned SDK, read from the SDK's
  `PluginSdkHostReleases` table: SDK 3.19.0 is first shipped by host 0.12.0. It is a host version, never an SDK
  version. `sdkPackageVersion` names the pinned package (3.19.0); the SDK build stamps it. `PluginManifestTests` pins
  both.
- `entryPoint` is the full name of the plugin class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.
- `settings` hold the API key, the API password and the test mode switch; the host maps them to the
  `RegistrarConnection` it hands over, and the plugin reads nothing else.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`: the host already
  loads it.
- **Reach Internet.bs only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **Production and the test environment never mix.** `InternetBsConnection.TryCreate` is the one place that picks the
  address; a connection whose test mode and address disagree is refused and nothing is sent.
- **The key and the password travel in the form body of a POST, never in the address**, because an address ends up in
  proxy and server logs.
- **Never log or report a key, a password, an authorization code, a contact or a registrar response body.** Internet.bs
  error answers echo the rejected value, so neither the `message` nor the `val` of an error is ever read.
- **Refusals, missing domains and unsupported operations are outcomes**, never exceptions. Throw only when the result is
  unknown (429, 5xx, a deadline, an answer that is not Internet.bs', an error code the plugin does not know), so the
  host retries.
- **Every change reads the registrar first**, so a repeat is answered `AlreadyApplied`; a registration and a transfer
  look at what the account holds before they order; a renewal is idempotent through `CurrentExpiresAt`.
- **No external product names, internal system names or real account data** in code, comments, fixtures or
  documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed
   `## [X.Y.Z]` with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release`
   environment, signs the package and uploads it to the plugin marketplace.
