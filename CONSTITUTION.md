# Constitution

Rules for anyone (human or AI assistant) changing this repository. If a task conflicts with a rule here, stop and ask before proceeding.

## 1. Mission and scope

A .NET MAUI app with one feature: the user types a short sentence and an on-device small language model extracts `object` and `color`.

| Input | object | color |
|---|---|---|
| I want a blue square | square | blue |
| I want a brown car | car | brown |
| I want a car | car | *(empty)* |

**Time box: 3 hours, hard limit.** When something does not fit, cut it and record it under "Left out / next steps" in the README.

**Out of scope:** persistence, networking, authentication, push, background jobs, localization, theming, iOS/Windows/Mac Catalyst, in-app model download.

## 2. Non-negotiables

1. **No cloud inference.** Extraction runs on the device with ONNX Runtime.
2. **Never guess.** A field that is not in the sentence is returned empty.
3. **No model weights in git.** The README explains how to obtain them.
4. **No secrets and no third-party or employer material** in this public repository.
5. **CI is green on `main`** and runs on every push and pull request.

## 3. Tech stack

| Area | Choice |
|---|---|
| SDK | .NET 11.0.100, pinned in `global.json` |
| UI | .NET MAUI, Android only (arm64) |
| MVVM | CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`) |
| Inference | ONNX Runtime GenAI (see §7) |
| Model | Small instruct model, int4, CPU. Chosen after the device spike and documented in the README |
| Tests | xUnit + NSubstitute |
| CI | GitHub Actions: unit tests + Android build |

## 4. Architecture

One app project. Each feature lives under `Features/<Name>/`; there are no feature modules or class libraries.

```
src/App/                     host: App, AppShell, MauiProgram, Platforms, Resources
src/App/Features/Ai/
  Pages/                     XAML views
  ViewModels/                screen state and commands
  UseCases/ (+ Interfaces/)  one user intention each, with the rules on its input
  Services/ (+ Interfaces/)  prompt, model-answer parsing, mapping to DTOs
  Providers/ (+ Interfaces/) runtime adapters and model files
  Models/                    domain rules
  Dto/                       what crosses to the ViewModel
  Exceptions/
  AiRegistration.cs          the feature's DI entry point
tests/App.Tests/Features/Ai/ mirrors the feature folders
```

Clean Architecture with MVVM:

- Dependencies point inward: Pages/ViewModels → UseCases → Services → Providers. `Models` depend on nothing.
- A layer reaches the next one only through its interface. Every UseCase, Service and Provider has one in the matching `Interfaces/` folder, and DI registers by interface. Static helpers beside them (prompt, parser, model file list) are not injected and need none.
- ViewModels depend only on UseCases or Services and receive DTOs, never domain types. Business rules never live in ViewModels or code-behind.
- Namespaces follow folders. A folder exists only when something is in it.

`ITextGenerator` (prompt in, raw text out) is **the only runtime-specific seam**. Switching runtimes means one new Provider and one DI registration.

`App.csproj` targets `net11.0-android` and `net11.0`. The second one leaves out platform code (host, pages, DI wiring, runtime adapter), so unit tests need no Android toolchain.

A new feature is a new folder under `Features/` with its own `Register<Name>()`. Do not add projects or patterns (repositories, mediator, factories) that no feature needs.

## 5. Model output handling

Model output is untrusted text.

1. The prompt asks for JSON with exactly `object` and `color`.
2. The parser tolerates surrounding text and takes the first valid JSON object.
3. **Grounding check:** a value is kept only if it appears in the user's sentence (case-insensitive, whole word). Otherwise it is empty.
4. **Color check:** a grounded `color` is kept only if its last word is a known color name ("navy blue" passes, "new" does not). Grounding proves a word is there, not that it is a color.
5. Unparseable output yields empty fields and a visible message. It never crashes and never shows raw model text as a result.

## 6. Code rules

- Constructor injection with primary constructors.
- `MauiProgram.cs` calls one `Register<Feature>()` per feature, which calls `RegisterViewModels/Pages/Services/UseCases/Providers`.
- Lifetimes: ViewModel, Page and UseCase transient; Service and Provider singleton.
- Pages are registered in DI and have a Shell route (a `ShellContent` in `AppShell.xaml` for a root page).
- Async commands set `IsBusy` and reset it in `finally`; the page shows a busy indicator bound to it.
- XAML: colors and styles come from resources, never inline values; 2-space indentation.
- C#: file-scoped namespaces, `_camelCase` private fields, braces always, short methods. `.editorconfig` records the style.
- Model loading and inference run off the UI thread and accept a `CancellationToken`.
- Nullable enabled, no new warnings, no unused `using` directives.
- Code, comments, commits and documentation in English.

## 7. Known risks

- ONNX Runtime GenAI has an open Android issue for MAUI ([onnxruntime-genai#2243](https://github.com/microsoft/onnxruntime-genai/issues/2243)): the Linux `libonnxruntime.so` can be packaged instead of the Android one.
- **Spike first:** load the model and generate one token on the emulator before building UI or structure. Limit: 45 minutes.
- Fallback if the spike fails: base `Microsoft.ML.OnnxRuntime` with our own generation loop, behind the same `ITextGenerator`.

## 8. Testing

- xUnit and NSubstitute. Names are `MethodName_Scenario_ExpectedResult`; bodies are Arrange, Act, Assert.
- Unit tests cover the parser, the grounding check, the extraction service (with a fake `ITextGenerator`), the use case and the ViewModel, including the three examples in §1 and malformed output.
- Inference on the device is verified manually and shown in the video. CI does not download the model.

## 9. Definition of done

- [ ] The three examples in §1 work on the Android emulator
- [ ] Unit tests pass locally and in CI
- [ ] README: how to run, how to get the model, decisions, runtime switching, left out / next steps, how AI was used
- [ ] No weights, build output or local tool folders committed

## 10. Working with AI

- Verify package APIs and platform support against current documentation, not memory.
- Report what was not verified. Never claim a device run that did not happen.
- Note in `docs/ai-log.md` where AI helped and where its output was corrected. This feeds the README and the video.
