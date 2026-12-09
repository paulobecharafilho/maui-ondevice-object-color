#!/usr/bin/env bash
# Copies the model into the app's private storage. Needs an installed Debug build (run-as) and one device.
set -euo pipefail

PACKAGE="com.paulobechara.arionkoder"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MODEL="$ROOT/models/qwen2.5-0.5b-instruct-int4"
ADB="${ADB:-$(command -v adb || echo "$HOME/Library/Android/sdk/platform-tools/adb")}"

[ -f "$MODEL/model.onnx.data" ] || { echo "No model in $MODEL. Run scripts/build-model.sh first." >&2; exit 1; }

"$ADB" shell am force-stop "$PACKAGE"
"$ADB" shell "run-as $PACKAGE sh -c 'umask 077; mkdir -p files/model'"
for file in "$MODEL"/*; do
    name="$(basename "$file")"
    # The name is interpolated into a device shell command.
    [[ "$name" =~ ^[A-Za-z0-9._-]+$ ]] || { echo "Unexpected file name: $name" >&2; exit 1; }
    echo "Pushing $name"
    # Streams straight into app storage, without a second copy in /data/local/tmp.
    # `shell -T` is binary safe and, unlike `exec-in`, waits for the device to finish writing.
    "$ADB" shell -T "run-as $PACKAGE sh -c 'umask 077; cat > files/model/$name.part'" < "$file"
    expected="$(wc -c < "$file" | tr -d ' ')"
    actual="$("$ADB" shell run-as "$PACKAGE" stat -c %s "files/model/$name.part" | tr -d '\r')"
    [ "$expected" = "$actual" ] || { echo "$name is incomplete: $actual of $expected bytes" >&2; exit 1; }
    # Renamed only once complete, so an interrupted push never looks like a model.
    "$ADB" shell run-as "$PACKAGE" mv "files/model/$name.part" "files/model/$name"
done
echo "Model ready on the device."
