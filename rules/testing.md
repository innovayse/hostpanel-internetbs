# Testing

> **Required:** every member documented (tests included), every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md)

A change is finished when its tests exist and pass. Tests are written with the code, in the same change.

## The test project

`tests/Innovayse.Hostpanel.Plugins.InternetBs.Tests` mirrors `src/`: `Domain/`, `Application/`, `Infrastructure/`,
plus `Architecture/` and `Support/` (fakes and the one helper that reads the repository). xUnit, plain `Assert`.

| Folder | Tests | Against |
|---|---|---|
| `Domain/` | every rule and value type: names, the connection, DNS names, contacts | nothing, pure |
| `Application/` | the plugin through its public surface, including the `RegistrarContract` checks of the SDK | a fake Internet.bs behind a fake `IPanelTransport` |
| `Infrastructure/` | the HTTP layer and the client: form body, address, limits, deadline, the error codes, what a failure reveals | a scripted message handler |
| `Architecture/` | the layer rules, and the house rules the compiler does not enforce, read from the source files | the compiled assembly and the sources |
| root | manifest, release metadata and ownership | the files of the repository, through `Support/RepositoryFiles` |

Test names are `Method_Scenario_Expectation`. Every test class is `sealed` and every class and method carries an XML
summary. A test name that claims a specific failure must assert it.

## Rules

- **No network, ever.** Internet.bs is a fake `HttpMessageHandler` (`FakeInternetBsServer`) that keeps the state of a
  few domains, their DNS records and forwarding rules, checks the key and password, applies the changes it is sent and
  records every request. Its answers copy the shape of the answers of the Internet.bs test environment
  (`Support/InternetBsReplies`), with synthetic values.
- **No mocks of our own code.** Real classes run; only the outside (the HTTP handler, the transport, the clock) is
  replaced by a fake. A mocking library is not used.
- **Idempotency is tested with the SDK's `RegistrarContract`** (repeats, reads that answer values, an unknown domain,
  the connection test, secrets in printed results), and with the lost-answer case: the fake applies a change and then
  drops the answer, and the retry must find the work done and never register twice.
- **Secrets never leak.** Tests assert that the key, the password, an authorization code and the personal data of a
  contact do not appear in a request address, a log line, an exception message or a printed record.
- **Fixtures are synthetic.** No real host name, key or account data; addresses are from the documentation ranges.
- **One helper reads the repository** (`Support/RepositoryFiles`).

## Running

Run the build and the tests in a container, with the repository's `.editorconfig` in the build; warnings are errors:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```
