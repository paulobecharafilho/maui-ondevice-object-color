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
dotnet build src/App -f net11.0-android -t:Run -p:EmbedAssembliesIntoApk=true
scripts/push-model.sh   # after the install; it stops the app, so reopen it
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

## Extraction core and CI

An AI assistant (Claude Code) wrote the tests first, then the prompt, parser, grounding check, service, workflow and APK check.

### Real model output with the first version of the prompt

Emulator (`Pixel_8_Pro_API_34`, Debug build), through `ExtractionService`:

| Sentence | object | color | Time |
|---|---|---|---|
| I want a blue square | square | blue | 6.3 s (includes model load) |
| I want a brown car | car | brown | 1.0 s |
| I want a car | car | *(empty)* | 0.4 s |

The prompt uses two examples that are not the challenge sentences, so the results above are not the model repeating them.

### Observed on the Mac (same model files and chat format)

- The model sometimes adds a stray closing brace (`{...}}`). The parser takes the first valid object.
- Hyphens and apostrophes separate words: `car` counts as present in "car-pet".
- **Grounding is not understanding.** "hello there" returned object `hello` and color `there`: both words are in the sentence, so both passed. Fixed below.

### Wrong colors, found after the first commit

The user asked what happens with unknown words. The first tests used a fake generator, so they proved parsing and grounding and said nothing about the model; only the three challenge sentences and a few others had been tried on it. On 35 sentences the real model scored 20, with 9 wrong colors ("I need a new laptop" gave color `new`).

Fix: three more prompt examples (an adjective that is not a color, a compound color, a sentence with neither field) and a list of known color names in the core.

`ORT_DISABLE_TELEMETRY=1 dotnet run eval/run.cs`, on the Mac with the same model files and the app's adapter ("before" is the same script against the core of the first version):

| Set | Correct before | Correct after | Wrong colors before | Wrong colors after |
|---|---|---|---|---|
| Tuning (35, used to choose the fix) | 20 | 27 | 9 | 0 |
| Held-out (20, written before the first run, not tuned on) | 8 | 11 | 4 | 2 |

- The held-out score is the honest one: a small model, often wrong. Both remaining wrong colors are shortened compounds ("pale pink" shown as `pink`).
- Most misses are the object: the color word returned as the object (`burgundy` for "burgundy armchair"), the color or an adjective attached (`red bicycle`, `old guitar`), or left empty.
- Some sentences that were right before are now wrong ("white fridge" now gives object `white fridge`).
- The final prompt had not been run on the emulator in that change; it was afterwards (see "After the color fix").

### Review

A security review found that an invisible character or a rare letter could split a word and pass the whole-word check, that input had no length limit (now 500 characters), and that the APK check would pass on empty tool output. All three fixed. Not done: NuGet lock files.

### CI

- Runs on `ubuntu-24.04`, which ships the Android platform and JDK needed, so the workflow accepts no SDK license.
- `scripts/check-apk.sh` fails the build if the APK declares a network permission or registers a telemetry initializer. Tried locally on the Release APK: it passes, and fails when the manifest removals are dropped.
- The workflow had not run when this was written, because nothing was pushed. It has passed on pull requests since.

## UI and README

An AI assistant (Claude Code) wrote the view model tests first, then the view model, page, README and video outline.

### Checked on the emulator

`Pixel_8_Pro_API_34`, airplane mode, Debug build installed with the README command: the three challenge sentences gave the expected fields; "???" showed the not-understood message; with the model folder renamed the app listed the missing files and kept running; Extract was disabled for blank input and while running. "hello there" returned `hello` / `there` (fixed since).

The sentences, the not-understood message and the missing-model message were repeated on the final build. The disabled-while-running state was observed before the last change to the view model; the discard of an outdated result is covered by a unit test only.

### Where the output had to be corrected

- An accessibility description on the input replaced its text in the Android view tree. Found while driving the emulator; removed.
- Security review: editing the sentence during a run could leave the old result under the new text; only the read-only input prevented it. The view model now discards it.

### Emulator trouble

The first install failed after Android system services stopped responding under load; a reboot of the emulator fixed it. The cause was not investigated.

### After the color fix

Same emulator, airplane mode, Debug build of the final code: the three challenge sentences gave the expected fields; "I need a new laptop" gave `laptop` and no color; "hello there" showed the not-understood message (it returned `hello` / `there` in the checks above, made before the fix). "Show me the black shoes" gave `black shoes` and no color; "She wants a pale pink scarf" gave `scarf` / `pink`. The evaluation was rerun on the Mac with the same totals.

Latency, measured with a temporary log around the generator call (not committed), six launches of three sentences each: first call including model load 4.1 to 19.8 s; later calls 1.0 to 2.4 s except one of 5.6 s and one of 33.3 s. The Mac's load average was between about 13 and 55 where sampled, so no comparison with the earlier, shorter prompt is possible.

## Feature folders

### The AI's structure was rejected

The assistant had put the logic in a separate `Extraction.Core` project, with all files side by side. The user rejected it: the code looked mixed, with no folders for pages, view models, use cases, services or interfaces, and they preferred a feature folder inside the app to another module. The assistant then reorganized it into `src/App/Features/Ai/` and wrote the layering rules into `CONSTITUTION.md`.

### Trade-off found on the way

Adding plain `net11.0` to the app's target frameworks was not enough: restore evaluates every framework, so `dotnet test` failed (NETSDK1139) with the Android workload hidden. The assistant stopped and reported two options; another AI session coordinating the work chose the `UnitTestsOnly=true` flag over requiring the workload for tests.

### Caught in review

The `models/` ignore rule, meant for the weights, also matched `Features/Ai/Models/` on the Mac's case-insensitive file system. A new file there was never staged, so the commit would not have built, while every local check passed because it ran on the working tree. The rule is now anchored to the root, and the build is repeated from an export of what is staged.

### Checked after the move

Same emulator, airplane mode, Debug build installed with the README command: the three challenge sentences gave the expected fields; "I need a new laptop" gave `laptop` and no color; "hello there" showed the not-understood message; with the model folder renamed the app listed the missing files and kept running; during a first run the indicator showed and Extract was disabled. The Release APK has the same manifest, permissions and file list as one built from the commit before the move. The emulator first showed "not responding" system dialogs and had to be rebooted.
