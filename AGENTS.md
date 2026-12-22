# AGENTS.md

The global agent rules load from `~/homebase/global.md`, and the workflow from
the installed dkstack skills. This file holds only what is true of Folium.

## Project facts

- Folium is an offline-first Android book library in .NET 10 and Avalonia. The [README](README.md) describes its behavior and [CONTEXT.md](CONTEXT.md) its terms.
- Current specification: [Stack redesign](docs/specs/stack-redesign.md). Its [screens](docs/specs/stack-redesign/screens.html) are the approved design.
- Design tokens: [docs/design/tokens.json](docs/design/tokens.json), described in [docs/design/README.md](docs/design/README.md).
- `src/Folium` has no Android type. Android code is in `src/Folium.Android`.
- The SDK and the workload set are pinned in [global.json](global.json) with no roll-forward.
- Quality gates and their thresholds: [docs/quality-gates.md](docs/quality-gates.md).
- Releases: [docs/releasing.md](docs/releasing.md). Only the owner releases.

## Verification

Run these commands from the repository root, after `dotnet restore --locked-mode`:

- Format: `dotnet format --verify-no-changes --no-restore`
- Build: `dotnet build --configuration Release --no-restore`
- Test: `dotnet test --project tests/Folium.Tests/Folium.Tests.csproj --configuration Release --no-build --no-restore`
- One test class: add `-- --filter-class Folium.Tests.<Class>` to the test command.
- Complexity: CI fails a method in `src/Folium` with a CRAP score above 8, and full coverage does not lower a complexity of 9 or more. After you add branches to a method, let the `crap` CI job pass before you ask for a review: `gh workflow run ci.yml --ref <branch>`.
- Design: `python3 -B -m unittest discover -s docs/design -p 'test_*.py'`, `python3 tools/design/build_lucide.py --check` and `python3 -B docs/research/check_contrast.py`
- Device: see [docs/device-verification.md](docs/device-verification.md). Use a connected phone.
