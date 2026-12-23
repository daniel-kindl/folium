#!/usr/bin/env bash
# The CRAP job of .github/workflows/ci.yml on this machine. It uses the tool commit that ci.yml pins.
# The full report is in TestResults/crap.log. Exit code 2 means that a method is above the threshold.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
results="$PWD/TestResults"
log="$results/crap.log"
cache="${XDG_CACHE_HOME:-$HOME/.cache}/folium-crap"
tool="$cache/crap4csharp"
mkdir -p "$results" "$cache/bin"

pin="$(sed -n 's/.*checkout --detach \([0-9a-f]\{40\}\).*/\1/p' .github/workflows/ci.yml)"
if [[ ! "$pin" =~ ^[0-9a-f]{40}$ ]]; then
    echo "ci.yml does not pin one crap4csharp commit." >&2
    exit 1
fi

if [[ ! -d "$tool/.git" ]]; then
    git clone --quiet https://github.com/microsoft/crap4csharp.git "$tool"
fi
if ! git -C "$tool" cat-file -e "$pin^{commit}" 2>/dev/null; then
    git -C "$tool" fetch --quiet origin
fi
git -C "$tool" checkout --quiet --detach "$pin"

# The tool calls `dotnet test` for the coverage. The wrapper must be the first dotnet on PATH.
DOTNET_CRAP_REAL="$(type -P dotnet)"
cp tools/crap-coverage-dotnet "$cache/bin/dotnet"
chmod +x "$cache/bin/dotnet"
export DOTNET_CRAP_REAL PATH="$cache/bin:$PATH"
# The tool targets an older .NET. A CI machine has that runtime, a clone with only the pinned SDK does not.
export DOTNET_ROLL_FORWARD=Major

files=()
while IFS= read -r file; do
    files+=("$file")
done < <(find src/Folium -type f -name '*.cs' -not -path '*/bin/*' -not -path '*/obj/*' | sort)
if [[ "${#files[@]}" -eq 0 ]]; then
    echo "No C# files found under src/Folium." >&2
    exit 1
fi

# The coverage wrapper accepts one report only, so an old one makes it fail.
rm -rf coverage
trap 'rm -rf coverage' EXIT
status=0
dotnet run --project "$tool/src/Crap4CSharp" --configuration Release -- "${files[@]}" >"$log" 2>&1 || status=$?
sed -i 's/\x1b\[[0-9;]*m//g' "$log"
if [[ "$status" -ne 0 ]]; then
    # A failed test stops the coverage, so show it first. Otherwise show the methods at the threshold or above.
    grep -E -A 14 '^failed ' "$log" | head -n 80 || awk 'NF > 1 && $(NF - 1) ~ /%$/ ? $NF > 8 : /^CRAP|^Method|rror/' "$log" | tail -n 25
    echo "FAIL: CRAP, exit code $status. Full report: $log" >&2
    exit "$status"
fi
echo "PASS: no method in src/Folium has a CRAP score above 8. Full report: $log"
