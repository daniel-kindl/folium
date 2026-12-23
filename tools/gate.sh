#!/usr/bin/env bash
# The checks before a merge. The build job of CI runs `tools/gate.sh build`, which leaves out CRAP: the crap job runs it.
# It stops at the first failure. The full output of each step is in TestResults/gate/, and CI also prints it.
# The mutation job runs only in CI.
set -euo pipefail

part="${1:-all}"
if [[ "$#" -gt 1 || ! "$part" =~ ^(all|build)$ ]]; then
    echo "Usage: tools/gate.sh [build]" >&2
    exit 64
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
logs="$PWD/TestResults/gate"
rm -rf "$logs"
mkdir -p "$logs"

step() {
    local name="$1" started="$SECONDS" status=0
    shift
    if [[ "${CI:-}" == true ]]; then
        echo "::group::$name"
        "$@" 2>&1 | tee "$logs/$name.log" || status=$?
        echo "::endgroup::"
    else
        "$@" >"$logs/$name.log" 2>&1 || status=$?
    fi

    if [[ "$status" -eq 0 ]]; then
        echo "PASS: $name ($((SECONDS - started)) s)"
        return
    fi

    echo "FAIL: $name, exit code $status"
    # The test runner prints each failure before its summary. Other tools print the errors last.
    grep -E -A 14 '^failed ' "$logs/$name.log" | head -n 80 || tail -n 30 "$logs/$name.log"
    echo "Reproduce: ${*@Q}"
    echo "Full output: $logs/$name.log"
    exit 1
}

step restore dotnet restore --locked-mode -p:Configuration=Release -p:NuGetAuditLevel=high -p:NuGetAuditMode=all -warnaserror:NU1903,NU1904
step format dotnet format --verify-no-changes --no-restore
step design-tokens python3 -B -m unittest discover -s docs/design -p 'test_*.py'
step lucide python3 tools/design/build_lucide.py --check
step contrast python3 -B docs/research/check_contrast.py
step build dotnet build --configuration Release --no-restore
step test dotnet test --project tests/Folium.Tests/Folium.Tests.csproj --configuration Release --no-build --no-restore \
    --results-directory "$logs/coverage" -- --coverlet --coverlet-output-format cobertura
step coverage python3 tools/check-coverage.py "$logs/coverage" --line-min 80 --branch-min 70
if [[ "$part" == all ]]; then
    step crap tools/crap.sh
fi

echo "PASS: gate ($part)"
