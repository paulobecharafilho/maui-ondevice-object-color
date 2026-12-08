# Object and color

A .NET MAUI Android app with one feature: type a short English sentence and a small language model running **on the device** extracts the `object` and the `color`.

| Sentence | object | color |
|---|---|---|
| I want a blue square | square | blue |
| I want a brown car | car | brown |
| I want a car | car | *(empty)* |

These are the results seen on an arm64 Android emulator in airplane mode.

## Run it

You need:

- .NET SDK 11.0.100 (pinned in `global.json`) with the Android workload: `dotnet workload install maui-android`
- Android SDK and JDK 21
- An **arm64** Android emulator or device (the app is arm64 only). Tested on a Pixel 8 Pro AVD, API 34, with 6 GB of RAM; the app uses about 800 MB
- [uv](https://docs.astral.sh/uv/) and Python 3.12, only to build the model

```bash
git clone https://github.com/paulobecharafilho/maui-ondevice-object-color.git
cd maui-ondevice-object-color

# 1. Build the model on your computer (once)
scripts/build-model.sh

# 2. Install and start the app on the running emulator (Debug build)
dotnet build src/App -t:Run -p:EmbedAssembliesIntoApk=true

# 3. Copy the model into the app, then open the app again
scripts/push-model.sh
```

Unit tests need neither Android nor the model:

```bash
dotnet test tests/Extraction.Core.Tests
```

### Getting the model

Weights are not in the repository. `scripts/build-model.sh` downloads [`Qwen/Qwen2.5-0.5B-Instruct`](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct) (Apache-2.0, pinned revision, about 1 GB plus Python packages) and converts it to int4 CPU ONNX with the ONNX Runtime GenAI model builder. The result, about 330 MB, goes to `models/` (git-ignored).

`scripts/push-model.sh` copies it into the app's private storage with `adb`. It needs the Debug build installed first (it uses `run-as`), stops the app, and expects a single connected device. Uninstalling the app deletes the model. If it is missing, the app says so and names the missing files.

## How a sentence becomes two fields

Model output is treated as untrusted text.

1. **Input.** Blank sentences cannot be submitted. Sentences are limited to 500 characters.
2. **Prompt.** The model is asked for JSON with exactly `object` and `color`, with two examples that are not the sentences above. Decoding is greedy, at most 64 new tokens.
3. **Parsing.** The first valid JSON object in the answer wins; text around it is ignored. A missing, `null` or non-string value is empty.
4. **Grounding.** A value is kept only if it appears in your sentence as whole words (ignoring case), and it is shown as you wrote it. A color the model invents is dropped.
5. **Failures.** If both fields end up empty, the screen says the sentence was not understood. A missing model, or an error the runtime reports, shows a message; a native crash or the system killing the app for memory cannot be caught. Raw model text is never shown.

### Known weakness

Grounding proves that a word is in the sentence, **not that the model understood it**. `hello there` returns object `hello` and color `there`: both words are present, so both pass. A color vocabulary or a stronger model would reduce this; neither is done here.

Other limits: synonyms and corrected spellings are rejected, hyphens and apostrophes separate words (`car` is found in `car-pet`), and only English with one object per sentence was considered.

## Decisions

**Model.** A 0.5B instruct model in int4 is small enough to copy to a phone and answered the three sentences correctly. Permissive license. No other model was compared.

**Structure.**

```
src/App/              MAUI host: the page, the runtime adapter, DI registration
src/Extraction.Core/  Plain net11.0: contracts, prompt, parser, grounding, service, view model
tests/Extraction.Core.Tests/
```

Dependencies point from `App` to `Extraction.Core`, which references neither MAUI nor ONNX Runtime. So everything except the screen and native inference is testable on any machine. There are two seams: `ITextGenerator` (prompt in, text out) and `IExtractionService` (sentence in, result out). No further layers: the app has one feature.

**Tooling.** ONNX Runtime GenAI 0.20.0 (it runs the token loop and tokenizer), CommunityToolkit.Mvvm, xUnit and NSubstitute. Android only.

**Offline by construction.** The GenAI and ONNX Runtime packages enable telemetry on Android by default and add the `INTERNET` permission. The app turns telemetry off, removes both telemetry initializers and removes the network permissions, in Debug and Release. `scripts/check-apk.sh` fails if they come back. Attaching a managed debugger may need `INTERNET` again; that was not tried.

**Testing.** Tests were written before the code and use a fake generator: they prove parsing, grounding and screen behavior, **not model quality**. Model quality, the page and native inference were checked by hand on the emulator.

**CI.** GitHub Actions on every push and pull request: unit tests, a Release Android build and the APK network check. It does not download the model. The workflow had not run when this was written.

## Switching runtimes

`ITextGenerator` is the only runtime-specific contract:

```csharp
Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default);
```

1. Add an implementation in `src/App/Inference/` (next to `OnnxGenAiTextGenerator`). It receives plain text, so it applies its model's chat format.
2. Register it in `InferenceRegistration.RegisterInference`.

The prompt, parser, grounding, view model and page stay as they are. What also belongs to the current runtime, and may need changes: the list of required files in `ModelFiles`, the two model scripts, the NuGet package and the telemetry entries in `AndroidManifest.xml`.

## Left out and next steps

- In-app model download; today the model is pushed with `adb`, so a Release build has no way to receive it.
- A cancel button. The code passes a cancellation token, but nothing triggers it and it was not exercised on the device.
- Guarding against the weakness above, and a wider set of sentences to measure accuracy.
- UI tests, and a physical device run.
- A corrupt (not just missing) model was not tested.
- NuGet lock files and hash-pinned Python packages.
- Build warning `XA0141`: a library inside the GenAI package is not 16 KB page aligned.
- A MAUI dependency still declares the biometric permissions, which the app does not use.
- iOS, persistence, localization and theming were out of scope.

## How AI was used

An AI coding assistant (Claude Code) wrote most of the code, tests, scripts and documentation, within rules and a spec kept in the repository (`CONSTITUTION.md`, `spec.md`, `plan.md`, `tasks.md`). Work was split into three slices, each with test-first development and separate security and code review passes by AI agents.

Its output needed correction. The main cases:

- Adding the runtime package as documented silently enabled telemetry and network access.
- The first manifest removals did nothing; checking the built APK showed it.
- The first model push script truncated files.
- Two successive versions of the generation loop dropped, then duplicated, the last token.
- Review found ways around the whole-word check (invisible characters, rare letters).

More detail in [`docs/ai-log.md`](docs/ai-log.md).
