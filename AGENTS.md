# AGENTS.md

The global agent rules load from `~/homebase/global.md`, and the workflow from
the installed dkstack skills. This file holds only what is true of Folium.

## Project facts

- Folium is an offline-first Android book library in .NET 11 and Avalonia. The [README](README.md) describes its behavior and [CONTEXT.md](CONTEXT.md) its terms.
- Current specification: [Stack redesign](docs/specs/stack-redesign.md). Its [screens](docs/specs/stack-redesign/screens.html) are the approved design of version 1.0. Where they differ from the specification, such as in the spine widths, the reading card and the bottom bar, the specification applies.
- Design tokens: [docs/design/tokens.json](docs/design/tokens.json), described in [docs/design/README.md](docs/design/README.md).
- `src/Folium` has no Android type. Android code is in `src/Folium.Android`.
- The SDK and the workload set are pinned in [global.json](global.json) with no roll-forward.
- Quality gates and their thresholds: [docs/quality-gates.md](docs/quality-gates.md).
- Website: `website/`, with its own [design](website/DESIGN.md) and [guide](docs/website.md). It is not part of the gate.
- Releases: [docs/releasing.md](docs/releasing.md). Only the owner releases.

## Verification

Run these commands from the repository root, after `dotnet restore --locked-mode -p:Configuration=Release`. A new machine first needs the SDK of `global.json` and `dotnet workload restore`, as in `ci.yml`.
The times are from a 2026 desktop, without the wait for another build.

- Fast check: `dotnet test --project tests/Folium.Tests/Folium.Tests.csproj --configuration Release --no-restore -- --filter-class Folium.Tests.<Class>` (about 12 s with the build of a change). `--filter-method "*<Name>"` runs one test.
- All tests: the same command without `-- --filter-class` (about 45 s). It includes the headless view tests.
- Format: `dotnet format --verify-no-changes --no-restore` (about 30 s). Without `--verify-no-changes` it fixes the layout.
- Complexity: `tools/crap.sh` (about 60 s). It fails a method in `src/Folium` with a CRAP score above 8, and full coverage does not lower a complexity of 9 or more. Run it after you add branches to a method.
- Design: `python3 -B -m unittest discover -s docs/design -p 'test_*.py'`, `python3 tools/design/build_lucide.py --check` and `python3 -B docs/research/check_contrast.py` (1 s together)
- Full check: `tools/gate.sh` (about 3 min 20 s). It is the `build` and `crap` jobs of CI. Run it before each handoff. The `mutation` job runs only in CI: `gh workflow run ci.yml --ref <branch>`.
- Website check: in `website/`, `npm ci`, then `npm run check` (about 30 s). It opens the built page in a real browser.
- Build the app for a phone: `dotnet build src/Folium.Android --configuration Verification --no-restore -p:FoliumVerification=true -p:ApplicationId=dev.danielkindl.folium.verify -p:DebugSymbols=true` (about 90 s, then 40 s). It has its own application ID, library and fake Open Library.
- Run: `python3 tools/android/verify.py --serial <serial> --flow start` (about 20 s). Ready when it prints `PASS: start`. Stop: `adb -s <serial> uninstall dev.danielkindl.folium.verify`.
- Exercise: `python3 tools/android/verify.py --serial <serial>` drives the real app on a connected phone (about 13 min, so run it in the background). Run only the flows of your change with `--flow add finish` (30 s to 2 min each). The flows are in [docs/device-verification.md](docs/device-verification.md).
- Reproduce: a failed gate step and a failed device flow print their command. For a failed test, use `--filter-method`. A device flow starts with the same data each time.
- Diagnose: a failed view test that uses `StackScreen` prints the visible text and the buttons under `Standard output`. The gate writes to `TestResults/gate/`, CRAP to `TestResults/crap.log`, and a device flow writes screenshots, the accessibility tree and the app log to `TestResults/android/<flow>/`.
- Oracle: `tests/`, `tools/android/`, `tools/check-coverage.py`, `tools/crap-coverage-dotnet`, `tools/crap.sh`, `tools/gate.sh`, `website/test/`, `docs/design/test_tokens.py`, `docs/research/check_contrast.py`, `.github/workflows/ci.yml`, `CodeMetricsConfig.txt`, `.editorconfig`, `Directory.Build.props`, `global.json`. Add new checks freely. Do not change or remove an existing expectation, skip or runner setting without the owner's decision. A new control name in `tools/android/screen_names.py` is not such a change.
