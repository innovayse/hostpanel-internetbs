# Hostpanel Internet.bs plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that sells and manages domains through
the Internet.bs reseller API. It is owned and published by Innovayse. It is an external plugin: a separate .NET class
library that references only the published `Hostpanel.Sdk` package and implements `IRegistrarOperationsPlugin` and
`IRegistrarEmailForwardingPlugin`. It ships as a signed package from this repository and is not part of the host.

- Plugin id: `internetbs`, type `Registrar`, capabilities `registrarOperations` and `registrarEmailForwarding`,
  manifest version 2. It needs a host from 0.12.0, the first one that ships the SDK this plugin is built on.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## Operator guide

### Settings

| Setting | Type | What to enter |
|---|---|---|
| API key (`api_key`) | secret | The API key of the Internet.bs reseller account. |
| API password (`api_password`) | secret | The API password of the same account. |
| Test mode (`test_mode`) | switch | On: every call goes to the test environment `testapi.internet.bs`. Off: to `api.internet.bs`. |

The key and the password are `secret` settings: the host stores them encrypted and never shows them again. The plugin
sends them only in the form body of an HTTPS POST to the host of the selected environment, never in an address, and
never writes them to a log line, an exception message or a result.

For the test environment Internet.bs publishes shared test credentials in its API documentation. That test account is
shared with every other tester: other people's domains and contacts are visible in it, and anything you enter there is
visible to them. Never enter real contact data in test mode. The test environment registers no real domain.

The Integrations page shows a status: healthy for a working production account, degraded for a working test account,
unavailable for missing or refused credentials and for an Internet.bs that does not answer.

### Was the plugin tested against the vendor test environment?

**Partly.** On 2026-12-02 every command this plugin sends was called by hand against `https://testapi.internet.bs/`
with the published test credentials, and the answers (members, words and error codes) are what the plugin reads and what
the fake server of the unit tests copies. That covered: the availability check, the domain info, a registration and its
repeat, a renewal, automatic renewal, the registrar lock, WHOIS privacy, a change of contacts (with organization and
second street line), the DNS record list, add, update (with a new priority) and remove, the e-mail forwarding list, add,
update and remove, the price list, the balance, the transfer start (refused for a name not open for it) and the
transfer cancel. The POST with a form body that the plugin uses was confirmed for `Domain/Info`, `Domain/Update` and the
DNS record commands; the other commands were called with the same parameters in the query string.

The plugin binary itself has **not** been run end to end against the test environment; its unit tests run against the
in-memory fake only. Run the connection test and one registration in test mode before taking it live. What the test
environment did not show is listed under "Assumptions to verify" below.

## What it does

One plugin instance serves one Internet.bs account, which arrives with each call as the `RegistrarConnection` the admin
saved. The plugin keeps no state between calls. The reference of a domain is its name, in lower case.

| Operation | Internet.bs command | Behaviour |
|---|---|---|
| Availability | `Domain/Check` | `AVAILABLE` / `UNAVAILABLE`. A premium name is reported unavailable (see below). Code 100002 (a name or TLD Internet.bs does not accept) is an invalid name. |
| TLD prices | `Account/PriceList/Get` (`version=2`) | Registration, renewal and transfer prices by period, exact decimals, in the currency of the list. Entries that are not a TLD (security products) are skipped. |
| Register | `Domain/Info`, `Domain/Create`, then `Domain/Update` for auto renew | See "How a repeat stays safe". All four contact roles are sent; a role the host has no contact for gets the registrant. |
| Transfer in | `Domain/Info`, `Domain/Transfer/Initiate` | One year only (the command takes no period). Answered as an order to poll. |
| Renew | `Domain/Info`, `Domain/Renew` | Idempotent through `CurrentExpiresAt`; answers the new expiry Internet.bs confirms. |
| Check an order | `Domain/Info` | `REGISTERED` / `REGISTRAR LOCKED` end the polling; `PENDING TRANSFER` and any other word keep polling. |
| Cancel a transfer | `Domain/Info`, `Domain/Transfer/Cancel` | Only while the domain shows `PENDING TRANSFER`; an active domain is refused as `TransferNotAllowed`. |
| Outgoing transfer | `Domain/RegistrarLock/Disable` | Unlocks the domain; the code comes from the authorization code read. |
| Authorization code | `Domain/Info` (`transferauthinfo`) | No code shown is `TransferNotAllowed`. |
| Nameservers | `Domain/Update` (`Ns_list`) | The same servers in any order and case are `AlreadyApplied`. |
| Registrar lock | `Domain/RegistrarLock/Enable` / `Disable` | Read from `registrarlock`. |
| WHOIS privacy | `Domain/PrivateWhois/Enable` (`type=FULL`) / `Disable` | Partial privacy counts as on. |
| Auto renew | `Domain/Update` (`AutoRenew=YES/NO`) | Read from `autorenew`. |
| Contacts | `Domain/Info`, `Domain/Update` | All four roles; the state is not compared (see below). |
| DNS records | `Domain/DnsRecord/List`, `Add`, `Update`, `Remove` | A, AAAA, CNAME, MX, TXT, NS. |
| E-mail forwarding | `Domain/EmailForward/List`, `Add`, `Update`, `Remove` | By source address; a mailbox name is completed with the domain. |
| Connection test | `Account/Balance/Get` | Changes nothing. Code 107002 is `AuthenticationFailed`. |

All calls go through the host's `IPanelTransport`; the plugin never creates its own `HttpClient`.

### Error codes

A refusal is read from the numeric `code` of a `FAILURE` answer and nothing else: the `message` and the `val` of a
detail echo the values that were sent (the test environment echoed a contact e-mail address), so they are never read
and never logged. Only these codes, all seen in the test environment, are placed:

| Code | Meaning | Answer |
|---|---|---|
| 107002 | Invalid API key and/or password | `AccessDenied` (connection test: `AuthenticationFailed`) |
| 100005 | Permission denied: the account does not hold the domain | `NotFound` |
| 100017 | Not available for registration | `DomainUnavailable` |
| 100002, 100003 | Invalid or missing parameter | `ContactInvalid` when a `details[].field` starts with `registrant_`, `admin_`, `technical_` or `billing_`; otherwise the reason of the operation |
| 106003 | Transfer not available for this domain | `TransferNotAllowed` |
| 100022 | Record or rule already exists | refusal of the operation (after the plugin found no identical one) |
| 100023, 104002 | Rule or record does not exist | `AlreadyApplied` on a removal |
| 104003 | A DNS record conflicts with a forwarding rule | refusal (`Other`) |

Any other code, a `FAILURE` without a code (the test environment answered one for a nameserver change it could not
make), an HTTP status other than 200, rate limiting (429), a server error (5xx), a missed deadline (60 s for the whole
call) and an answer that is not JSON throw. The result is then unknown, so the host keeps the order pending and retries;
nothing is ever reported as registered or refused on a guess.

### Not offered

The plugin offers an operation only when Internet.bs has it. These are not implemented, and the manifest does not
declare them:

- **WHOIS lookup** (`IRegistrarWhoisPlugin`). The SDK contract is a lookup of any name, also one the account does not
  hold. Internet.bs has no such command: the test environment answers `Domain/Whois` with code 107013, "API command
  does not exist". The domain info of a held domain is not a WHOIS lookup.
- **DNS management switch** (`IRegistrarDnsManagementPlugin`). Internet.bs has no command that turns its DNS hosting on
  or off; the record commands work for every domain of the account.
- **E-mail forwarding switch** (`SetEmailForwardingAsync`) answers `NotSupported`, for the same reason: a domain
  forwards the addresses it has rules for. Adding, changing and removing rules work.

These are vendor limits, documented here instead of being emulated.

### Further limits

- **Premium names** are reported unavailable (`Reason = Other`). The check answers `price.ispremium`, but the plugin
  has no confirmed member carrying the premium price, and selling the name at the host's list price would sell it below
  cost.
- **Transfers** cover one year: `Domain/Transfer/Initiate` takes no period, so a request for more years is refused
  before anything is sent.
- **Registry attributes** (`ExtendedAttributes`, needed by some country TLDs) are refused as `TldNotSupported` on a
  registration, a transfer and a change of contacts: the plugin has no confirmed way to send them and would otherwise
  buy the domain without them.
- **CAA and SRV records** are not written and are left out when a zone is read. A CAA add got an empty answer from the
  test environment, and an SRV record needs a weight and a port the SDK record has no member for.
- **Contact state**: Internet.bs stores the state in its own form (the test environment answered `Illinois` for `IL`),
  so the state is left out when the plugin decides whether the contacts are already as wanted.

## How a repeat stays safe

Internet.bs has no idempotency key for its orders (none of the commands above takes one), so:

- **State first.** A registration and a transfer read `Domain/Info` first. A domain the account holds is answered
  `AlreadyApplied` with its reference and nothing is bought; only code 100005 (not held) lets the order go on. Every
  other change also reads the state first, so a repeat finds the work done.
- **Lost answer.** When a registration was carried out but its answer was lost, the call throws (the result is unknown),
  the host retries, and the retry finds the domain and answers `AlreadyApplied`: the domain is never registered twice.
  The automatic renewal the first attempt may not have reached is switched on by the retry.
- **Renewals** are idempotent through `CurrentExpiresAt`: when the expiry Internet.bs shows is already at or past that
  date plus the years, the answer is `AlreadyApplied` and nothing is renewed.
- **Unknown results throw**, as listed under "Error codes". The plugin never retries by itself.
- **Bounded reads.** A whole call runs under one deadline of 60 seconds, and an answer longer than 8 MiB is not read to
  the end. An answer that did not come from the host, scheme and port of the environment is not trusted.

## Security

- The key and the password are `secret` settings, stored encrypted by the host.
- They are sent only in the form body of an HTTPS POST (the API accepts GET and POST); an address never carries them,
  because proxies and servers log addresses.
- No request, no response body and no vendor message is ever logged. A refusal is logged with the command and the
  failure name; a failed connection test with the exception type. Exception messages name the command, a fixed reason
  and, for an unknown error code, the number.
- Every printed record that holds the key, the password, an authorization code or a contact masks it.
- Production and the test environment never mix: the test mode picks the host, and a saved address of the other
  environment is refused before anything is sent.

## Assumptions to verify

The test environment did not show these; check them in test mode, and in production where the test environment cannot
tell:

- Whether the production API accepts calls only from server addresses allowed in the account settings. If it does,
  allow the address of the Hostpanel server there before the connection test.
- The answer of `Domain/Create` for a TLD that registers asynchronously: the plugin reads a `PENDING` order or product
  status as an order to poll.
- `privateWhois` on `Domain/Transfer/Initiate` (it is accepted on `Domain/Create`) and `type=FULL` on
  `Domain/PrivateWhois/Enable` as the documented values.
- What `Domain/Info` shows after a cancelled transfer. The plugin reads any word other than the three above as pending,
  and a cancel of a domain in such a state as already applied.
- The shape of `Domain/EmailForward/List` with more than one rule (the test environment answered an object keyed by a
  position number for one rule). In the test environment a rule changed with `Domain/EmailForward/Update` no longer
  appeared in the list afterwards and its removal answered code 107015; the plugin treats that code as an unknown
  result.
- The code for a refusal for lack of funds. None was seen, so such a refusal throws instead of answering
  `InsufficientFunds`.
- A nameserver change: the test environment answered `FAILURE` without a code for nameservers outside its test
  registry, which the plugin treats as an unknown result.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Run them in a container. Read `rules/` before changing anything. Releases are described in `rules/plugin.md`.

## Brand assets

The listing icon and the marketplace screenshots are not in the repository yet. Add the official square Internet.bs icon
as `src/Innovayse.Hostpanel.Plugins.InternetBs/assets/icon.png` (with `"icon": "assets/icon.png"` in `plugin.json` and
the copy step in both workflows), and the screenshots under `screenshots/`, before the first release.
