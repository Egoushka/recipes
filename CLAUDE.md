# CLAUDE.md — recipes

A .NET 10 minimal API: a cooking journal of versioned entries with text and meaning search, an MCP endpoint and an integration for the approvals phone shell. Public repository, MIT.

## Commands

- Build and test: `dotnet build recipes.slnx -c Release` then `dotnet test recipes.slnx -c Release --no-build`

Dev builds skip the Roslyn analyzers when `DOTNET_FAST_COMPILE=1` (the devbox `dotnet` shim sets it outside CI); `DOTNET_FAST_COMPILE=0 dotnet build` runs them locally. CI always runs them.
- Format check (CI runs it): `dotnet format recipes.slnx --verify-no-changes`
- In the Claude desktop sandbox `dotnet test` needs the sandbox off (vstest binds a local port), and `dotnet` lives in `$HOME/.dotnet`.

## Rules

- The spec is `docs/specs/2026-11-01-journal-v0.1.md`; each acceptance check there names the tests that prove it. Change the spec with the code.
- One code path: MCP tools and shell actions both call `JournalService` (`src/Recipes/Search`). Do not add a second save path.
- The signature code (`Shell/Signing.cs`) must keep matching approvals `contract/shell/` (`fixtures/signature-vectors.json` is a copy). Change both or neither.
- Screens are A2UI v0.9 documents built in `Shell/ShellScreens.cs`. They are not validated against the shell's schema in this repo's tests (spec A9); check them with approvals' `contract/shell/check-shell.mjs` before relying on a new component.
- Public repo: no hostnames, tokens, tailnet addresses or personal data. The seed is the generic gas-mark scale.
- Every number added (a limit, a window, a constant) carries its reason in a comment or is marked a starting value.
- Commits: Conventional Commits; squash-merge. Tags and CHANGELOG.md are cut with `ws release recipes --yes` (a release PR; version in `Directory.Build.props`) and, after it merges, `ws release recipes --tag vX` (feat minor, fix/perf patch, breaking major, minor below 1.0); the tag workflows (`release.yml`, `release-image.yml`) publish.
- `recipes doctor` (`src/Recipes/Diagnostics`) prints names of settings and whether they are set, never values, and redacts the whole report. A new setting goes in `Doctor.Settings`; `DoctorTests` plants secrets and must keep passing. `.github/outsider.sh` installs the latest published image like a stranger and must exit 0 after each release.
