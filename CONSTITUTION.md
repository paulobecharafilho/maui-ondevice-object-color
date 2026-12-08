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

```
src/App/              MAUI host: Pages, Inference (runtime adapters), MauiProgram.cs
src/Extraction.Core/  Plain net11.0: contracts, prompt, parser, extraction service, ViewModel
tests/Extraction.Core.Tests/
```

Dependencies point inward: `App → Extraction.Core`. `Extraction.Core` never references MAUI or ONNX Runtime, so it is testable on any machine.

Two contracts define the boundaries:

- `ITextGenerator`: prompt in, raw text out. **The only runtime-specific seam.** Switching runtimes means one new implementation and one DI registration.
- `IExtractionService`: sentence in, `ExtractionResult(Object, Color)` out. The only thing the ViewModel knows.

Do not add layers, projects or patterns (repositories, mediator, factories) that this single feature does not need.

## 5. Model output handling

Model output is untrusted text.

1. The prompt asks for JSON with exactly `object` and `color`.
2. The parser tolerates surrounding text and takes the first valid JSON object.
3. **Grounding check:** a value is kept only if it appears in the user's sentence (case-insensitive, whole word). Otherwise it is empty.
4. **Color check:** a grounded `color` is kept only if its last word is a known color name ("navy blue" passes, "new" does not). Grounding proves a word is there, not that it is a color.
5. Unparseable output yields empty fields and a visible message. It never crashes and never shows raw model text as a result.

## 6. Code rules

- Constructor injection with primary constructors. Services sit behind interfaces.
- Registrations live in `Register*()` extension methods called from `MauiProgram.cs`.
- No business logic in code-behind. ViewModels depend only on services.
- Model loading and inference run off the UI thread and accept a `CancellationToken`.
- Nullable enabled, no new warnings, no unused `using` directives.
- Code, comments, commits and documentation in English.

## 7. Known risks

- ONNX Runtime GenAI has an open Android issue for MAUI ([onnxruntime-genai#2243](https://github.com/microsoft/onnxruntime-genai/issues/2243)): the Linux `libonnxruntime.so` can be packaged instead of the Android one.
- **Spike first:** load the model and generate one token on the emulator before building UI or structure. Limit: 45 minutes.
- Fallback if the spike fails: base `Microsoft.ML.OnnxRuntime` with our own generation loop, behind the same `ITextGenerator`.

## 8. Testing

- Unit tests cover the parser, the grounding check and the extraction service (with a fake `ITextGenerator`), including the three examples in §1 and malformed output.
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
