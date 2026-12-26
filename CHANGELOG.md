# Changelog


## v0.2.0 (2026-12-26)

### Features
- Recipes doctor, --version and outsider clean-install check (#16)

### Fixes
- **ci:** The quickstart runs on the .NET 11 SDK the code needs, and an unconfigured release job is skipped, not red (#23)

### Other
- Publish ghcr.io/egoushka/recipes:sha-<head> for each PR (nickel preview stacks) (#5)
- Repo contract files (ws repos apply) (#6)
- **deps:** Bump the all group with 3 updates (#7)
- Dependabot patch and minor bumps merge themselves on green (#9)
- Call the shared reusables (Egoushka/ci@v1) (#10)
- Add missing Dependabot ecosystems (#11)
- Add docs/guide for hrabovskyi.online (#15)
- Repo contract files (ws repos apply) (#17)
- README in the shared README system (#18)
- Link the guide in the repo, the site page answers 404 (#19)
- Move to .NET 11 (#20)
- Repo contract files (ws repos apply) (#21)
- **release:** Ws release owns the tags, drop release-please (#24)
- **guide:** Describe the phone shell instead of linking a private repo

### Performance
- **build:** Skip analyzers in dev builds, keep them in the gate (#22)


