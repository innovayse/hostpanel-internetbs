# Naming

> **Required:** every member documented, every block braced, every change tested.
> [code-style.md](code-style.md) for style, [plugin.md](plugin.md) for the layout.

## C#

- **PascalCase** for types, members, constants and enum values. Private fields are `_camelCase`;
  constants and static readonly fields are PascalCase.
- **Project, namespace and folder** `Innovayse.Hostpanel.Plugins.InternetBs`, the namespace equal to the folder. Tests
  are `Innovayse.Hostpanel.Plugins.InternetBs.Tests`.
- **Assembly name** `Innovayse.Hostpanel.Plugins.InternetBs`, the same as the project and the namespace.
- **Types** are named for the vendor concept, prefixed with `InternetBs`. The entry point is
  `InternetBsRegistrarPlugin`.
- **Ports** are `IInternetBsApi` and the like, in `Application/Interfaces/`.
- **No `*Request` or `*Response` suffix** on a type that is not a vendor wire shape.
- **Tests** are `Method_Scenario_Expectation`.

## The plugin id and the settings

- The plugin id in `plugin.json` is lower case letters, digits and single hyphens, and never
  changes once released: operators' stored settings are keyed by it.
- Setting keys in `plugin.json` are never renamed in a release. The host maps them to the
  `RegistrarConnection` it hands over, so the plugin reads no setting itself.

## Wire names

Internet.bs takes its parameters as form fields (`Domain`, `Registrant_FirstName`, `Ns_list`) and answers flat JSON
with lower case member names (`status`, `expirationdate`, `transferauthinfo`). Every parameter name is a constant in
`Infrastructure/Configuration/InternetBsParameters` and every command path a constant in
`Infrastructure/Configuration/InternetBsCommands`. The answers are read member by member with `JsonDocument` in
`Infrastructure/Mapping/`, by exact name, so an answer member the plugin does not read is never bound by accident.

## Values are never renamed

A renamed C# identifier must not change a stored or transmitted value (an enum is written by
name or by an explicit number, never by an accident of declaration order).
