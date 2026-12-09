# Object and color

A .NET MAUI Android app with one feature: type a short English sentence and a small language model running **on the device** extracts the `object` and the `color`.

| Sentence | object | color |
|---|---|---|
| I want a blue square | square | blue |
| I want a brown car | car | brown |
| I want a car | car | *(empty)* |

These are the results seen on an arm64 Android emulator in airplane mode. Beyond these sentences the model is often wrong: see [How good is it](#how-good-is-it).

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
dotnet build src/App -f net11.0-android -t:Run -p:EmbedAssembliesIntoApk=true

# 3. Copy the model into the app, then open the app again
scripts/push-model.sh
```

Unit tests need no Android toolchain and no model:

```bash
dotnet test tests/App.Tests -p:UnitTestsOnly=true
```

The flag drops the app's Android target framework. Without it, restore needs the Android workload.

### Getting the model

Weights are not in the repository. `scripts/build-model.sh` downloads [`Qwen/Qwen2.5-0.5B-Instruct`](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct) (Apache-2.0, pinned revision, about 1 GB plus Python packages) and converts it to int4 CPU ONNX with the ONNX Runtime GenAI model builder. The result, about 330 MB, goes to `models/` (git-ignored).

`scripts/push-model.sh` copies it into the app's private storage with `adb`. It needs the Debug build installed first (it uses `run-as`), stops the app, and expects a single connected device. Uninstalling the app deletes the model. If it is missing, the app says so and names the missing files.

## How a sentence becomes two fields

```mermaid
flowchart TD
    sentence["Typed sentence"] --> ui["ExtractionPage and ExtractionViewModel"]
    ui --> useCase["ExtractObjectColorUseCase<br/>trim, length limit"]
    useCase -- "blank or too long" --> check
    useCase --> service["ExtractionService<br/>builds the prompt"]
    service --> provider["ITextGenerator<br/>on-device model"]
    provider -- "raw text" --> rules["ExtractionService<br/>parse, grounding, color check"]
    rules --> check{"Both fields empty?"}
    check -- "no" --> fields["object and color<br/>one of them may be empty"]
    check -- "yes" --> unknown["Empty fields and<br/>'not understood' message"]
    provider -- "model missing or runtime error" --> failure["Empty fields and<br/>a message"]
```

Model output is treated as untrusted text.

1. **Input.** Blank sentences cannot be submitted. Sentences are limited to 500 characters.
2. **Prompt.** The model is asked for JSON with exactly `object` and `color`, with five examples that are not the sentences above. Decoding is greedy, at most 64 new tokens.
3. **Parsing.** The first valid JSON object in the answer wins; text around it is ignored. A missing, `null` or non-string value is empty.
4. **Grounding.** A value is kept only if it appears in your sentence as whole words (ignoring case), and it is shown as you wrote it. A color the model invents is dropped.
5. **Color check.** A color is shown only if its last word is a known color name, so `navy blue` passes and `new` does not.
6. **Failures.** If both fields end up empty, the screen says the sentence was not understood. A missing model, or an error the runtime reports, shows a message; a native crash or the system killing the app for memory cannot be caught. Raw model text is never shown.

## How good is it

**Not very.** `eval/run.cs` runs the real model through the app's adapter, use case and extraction service. A sentence counts as correct only if both fields match. "First version" is the earlier two-example prompt without the color check.

| Set | Correct, first version | Correct, now | Wrong colors, first version | Wrong colors, now |
|---|---|---|---|---|
| Tuning (35 sentences, used to choose the fix) | 20 | 27 | 9 | 0 |
| Held-out (20 sentences, not tuned on) | 8 | **11** | 4 | **2** |

The held-out row is the honest one: **11 of 20, with 2 wrong colors**. The held-out sentences were written before their first run, though the git history cannot prove it. These are small sets run on a Mac, not a benchmark.

```bash
ORT_DISABLE_TELEMETRY=1 dotnet run eval/run.cs   # needs the model and the Android workload; CI does not run it
```

What goes wrong:

- **Compound colors get shortened.** Both remaining held-out wrong colors: `dark blue` shown as `blue`, `pale pink` as `pink`.
- **The object is the weak field.** It can be empty, be the color word (`burgundy` for "burgundy armchair"), or carry an adjective (`black shoes`, `old guitar`). Only the color is checked against a list.
- **The fix made some objects worse.** "We are looking for a white fridge" now gives object `white fridge`, and "Give me an ochre vase" gives an empty object.
- **Unlisted or invented colors are left empty**, by design.

Other limits: synonyms and corrected spellings are rejected, hyphens and apostrophes separate words (`car` is found in `car-pet`), and only English with one object per sentence was considered.

### Speed

Debug build on the Pixel 8 Pro emulator above, airplane mode, timed around the generator call: the first sentence after opening the app, including model load, took 4 to 20 s; later ones usually 1 to 2.5 s, with single runs of 6 s and 33 s. The host computer was heavily loaded, so read these as rough.

## Decisions

**Model.** A 0.5B instruct model in int4 is small enough to copy to a phone and answers the three sentences correctly, but its wider accuracy is poor (above). Permissive license. No other model was compared.

**Structure.**

```
src/App/                      one MAUI project: host, Platforms, Resources
  Features/Ai/
    Pages/ ViewModels/        the screen and its state
    UseCases/                 rules on the typed sentence
    Services/                 prompt, parsing, mapping to the result DTO
    Providers/                ITextGenerator, ONNX Runtime GenAI, model files
    Models/                   grounding and color rules
    Dto/ Exceptions/
    AiRegistration.cs         the feature's DI entry point
tests/App.Tests/Features/Ai/  mirrors the feature folders
eval/                         sentences and a script that score the real model
```

The folder layout is a deliberate choice that shows how the author likes to structure a project: Clean Architecture with MVVM, organized by feature. Dependencies point inward (Pages and ViewModels → UseCases → Services → Providers; Models depend on nothing), each layer is reached through an interface, and the ViewModel only sees DTOs. The cost is real: this is more folders and types than one feature needs, and the use case does little beyond checking the input. The benefit is that a new feature is a new folder under `Features/` with the same shape and one registration call. The rules are in [`CONSTITUTION.md`](CONSTITUTION.md).

It is one project, not a module per feature, so nothing but review stops a layer from reaching the wrong way. `App.csproj` also targets plain `net11.0`, without the host, pages, DI wiring and runtime adapter, which keeps the rest testable without Android. The price: a machine without the Android workload has to pass `-p:UnitTestsOnly=true`, and platform-bound files are listed by hand in the project file.

**Tooling.** ONNX Runtime GenAI 0.20.0 (it runs the token loop and tokenizer), CommunityToolkit.Mvvm, xUnit and NSubstitute. Android only.

**Offline by construction.** The GenAI and ONNX Runtime packages enable telemetry on Android by default and add the `INTERNET` permission. The app turns telemetry off, removes both telemetry initializers and removes the network permissions, in Debug and Release. `scripts/check-apk.sh` fails if they come back. Attaching a managed debugger may need `INTERNET` again; that was not tried.

**Testing.** Tests were written before the code and use a fake generator: they prove parsing, grounding, the color check and screen behavior, **not model quality**. That gap hid the wrong colors at first. Model quality is now scored with `eval/run.cs`; the page, DI wiring and native inference were checked by hand on the emulator.

**CI.** GitHub Actions on every push and pull request: unit tests, a Release Android build and the APK network check. It does not download the model. Both jobs, unit tests and the Android build, have passed on pull requests.

## Switching runtimes

`ITextGenerator` is the only runtime-specific contract:

```csharp
Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default);
```

1. Add an implementation in `src/App/Features/Ai/Providers/` (next to `OnnxGenAiTextGenerator`). It receives plain text, so it applies its model's chat format.
2. Register it in `AiRegistration.RegisterProviders`.
3. If it needs Android or a package referenced only for Android, add its file to the `net11.0` exclusions in `App.csproj`.

The services, use case, checks, view model and page stay as they are. The prompt was tuned for this model, so score a new one with `eval/run.cs` (which includes the current adapter by path). What also belongs to the current runtime, and may need changes: the list of required files in `ModelFiles`, the two model scripts, the NuGet package and the telemetry entries in `AndroidManifest.xml`.

## Left out and next steps

- In-app model download; today the model is pushed with `adb`, so a Release build has no way to receive it.
- A cancel button. The code passes a cancellation token, but nothing triggers it and it was not exercised on the device.
- Better accuracy: compare other or larger models on a larger sentence set, with the object field first.
- Structured output. Today only the prompt asks for JSON; constrained decoding with a JSON schema (guidance in `GeneratorParams`) would enforce the format during generation. From inspecting the binaries in `Microsoft.ML.OnnxRuntimeGenAI` 0.20.0, the Android arm64 native library appears to be built without guidance support (it carries the message "Guidance is unavailable in this build … Rebuild with use_guidance=true" and no `llguidance` strings), while the macOS arm64 library includes it. This was not executed on a device. Next step: use it once the Android package ships guidance, or build GenAI for Android with `use_guidance`. It would constrain the format of the answer, not make the values right, and an answer cut off at the 64 new-token limit could still be incomplete, so the parser, grounding and the color check stay.
- UI tests, and a physical device run.
- A corrupt (not just missing) model was not tested.
- NuGet lock files and hash-pinned Python packages.
- Build warning `XA0141`: a library inside the GenAI package is not 16 KB page aligned.
- A MAUI dependency still declares the biometric permissions, which the app does not use.
- iOS, persistence, localization and theming were out of scope.

## How AI was used

An AI coding assistant (Claude Code) wrote most of the code, tests, scripts and documentation, within rules and a spec kept in the repository (`CONSTITUTION.md`, `spec.md`, `plan.md`, `tasks.md`). Work was split into slices, each test-first with separate review passes by AI agents. The feature-folder layout came last: the author rejected the structure the AI had proposed (a separate core project) and asked for this one.

Its output needed correction. The main cases:

- Adding the runtime package as documented silently enabled telemetry and network access.
- The first manifest removals did nothing; checking the built APK showed it.
- The first model push script truncated files.
- Two successive versions of the generation loop dropped, then duplicated, the last token.
- Review found ways around the whole-word check (invisible characters, rare letters).
- Passing tests suggested the extraction worked. They used a fake generator; a question from the author about unknown words led to scoring the real model, which showed color `new` for "I need a new laptop".

More detail in [`docs/ai-log.md`](docs/ai-log.md).
