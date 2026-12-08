#!/usr/bin/env bash
# Fails if the built APK can reach the network or starts the ONNX Runtime telemetry (spec FR-9).
# Usage: scripts/check-apk.sh <apk>   (needs ANDROID_HOME)
set -euo pipefail

APK="$1"
AAPT2="$(ls "${ANDROID_HOME:?}"/build-tools/*/aapt2 | sort -V | tail -n 1)"

# Captured first, so that an aapt2 failure stops the script instead of passing the checks.
permissions="$("$AAPT2" dump permissions "$APK")"
manifest="$("$AAPT2" dump xmltree --file AndroidManifest.xml "$APK")"

# Proves the dumps hold what the checks below search through.
grep -q '^package:' <<<"$permissions" && grep -q 'E: application' <<<"$manifest" || {
    echo "error: could not read the manifest of $APK" >&2
    exit 1
}

if grep -E 'android\.permission\.(INTERNET|ACCESS_NETWORK_STATE)' <<<"$permissions"; then
    echo "error: $APK declares a network permission" >&2
    exit 1
fi

if grep -F 'TelemetryInitializer' <<<"$manifest"; then
    echo "error: $APK registers a telemetry initializer" >&2
    exit 1
fi

echo "OK: no network permission and no telemetry initializer in $APK"
