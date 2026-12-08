# AI log

Raw notes for the README and the video.

## On-device generation

An AI assistant (Claude Code) wrote the scripts, the `ITextGenerator` seam, the ONNX Runtime GenAI adapter and the tests, and ran the emulator checks.

### Model and tools

| Item | Version |
|---|---|
| Model | `Qwen/Qwen2.5-0.5B-Instruct` (Apache-2.0), revision `7ae557604adf67be50417f59c2c2f167def9a775` |
| Build | int4, CPU, ONNX Runtime GenAI model builder (`scripts/build-model.sh`), about 330 MB |
| Python packages | onnxruntime-genai 0.20.0, onnxruntime 1.32.0, torch 2.15.0, transformers 5.27.0, onnx 1.23.2, onnx-ir 1.2.0 (Python 3.12) |
| NuGet | Microsoft.ML.OnnxRuntimeGenAI 0.20.0 (brings Microsoft.ML.OnnxRuntime 1.32.0) |

### Running it

```bash
scripts/build-model.sh
dotnet build src/App -t:Run -p:EmbedAssembliesIntoApk=true
scripts/push-model.sh   # after the install; it stops the app, so reopen it and tap "Run generation probe"
```

### Measured on the emulator

`Pixel_8_Pro_API_34` (arm64, 6 GB RAM), airplane mode, Debug build: first generation 5 to 8 s including model load, a repeated one about 0.6 s, app PSS about 800 MB.

### Where the output had to be corrected

- **Telemetry.** Adding the package as documented also enables Microsoft telemetry in ONNX Runtime and GenAI on Android and merges the `INTERNET` permission. Found while looking into a build warning about `libmat.so`. Fixed with `ORT_DISABLE_TELEMETRY` and by removing both initializer providers and the network permissions.
- **Manifest removals ignored.** The first `tools:node="remove"` entries did nothing until `AndroidManifestMerger` was set to `manifestmerger.jar`. Checked on the built APK, not on the source manifest.
- **Truncated model files.** The first push script used `adb exec-in`, which returned before the device finished writing. The size check caught it; the script now uses `adb shell -T`.
- **Last token.** The first loop dropped the final token when generation stopped at the length limit (found in review). The first fix then duplicated the last token on a normal stop; the emulator run showed it. The loop now appends only when the sequence grows.

### Checked, no change needed

- [onnxruntime-genai#2243](https://github.com/microsoft/onnxruntime-genai/issues/2243): the APK's `libonnxruntime.so` has the same SHA-256 as the one in the Android AAR.

### Known warning

- `XA0141`: `libmat.so` inside the GenAI AAR is not 16 KB page aligned. Third-party binary; not fixed here.
