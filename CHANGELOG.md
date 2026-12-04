# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2026-12-04

### Added

- The listing icon: the official Internet.bs logo from the vendor's website, shipped as `assets/icon.png` and named
  by `icon` in `plugin.json`, so the marketplace and the admin show it instead of the colour block.

## [1.0.0] - Unreleased

### Added

- First version: the Internet.bs registrar plugin for Hostpanel, built on `Hostpanel.Sdk` 3.19.0, for host 0.12.0 or later
  (`minHostVersion`, the first host release that ships `RegistrarContact.PhoneNumber`). It checks
  availability, reads the TLD price list, registers, transfers in, renews, cancels a transfer, prepares an outgoing
  transfer, reads the authorization code, sets nameservers, the registrar lock, WHOIS privacy, automatic renewal and the
  contacts, manages DNS records and e-mail forwarding rules, and tests the connection.
- The key and the password are secret settings and travel only in the form body of an HTTPS POST.
- A refusal is read from the numeric error code alone; an unknown code, a timeout and a server error throw, so an order
  is never reported as registered or refused on a guess. A registration and a transfer read the account first, so a
  retry after a lost answer never buys twice.
- A contact phone number is sent as `+CC.NNNN`, from the structured `RegistrarContact.PhoneNumber` of the host or, when
  that is missing, from the stored text only if it is already in that form; any other text is refused as an invalid
  contact. A create or transfer answer that the domain already exists is resolved by reading the account again.
- Not implemented, because Internet.bs has no such command: the WHOIS lookup and the DNS management switch.
