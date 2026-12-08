# Plan

Contract for `spec.md`, under `CONSTITUTION.md`. Time box: 3 hours.

## Baseline (coordinator, before slice 1)

- `git init` on `main` at the workspace root.
- Move the template project to `src/App/` (`App.csproj`, root namespace `ObjectColor`, `ApplicationId` unchanged), target `net11.0-android` only.
- Add `global.json` and a root `.gitignore` (build output, `models/`, `.qodo/`, `.github/modernize/`, `.DS_Store`).
- Leave the local tool folders where they are; never stage them.

## Slice Plan (bottom to top)

| # | Branch | Partial problem solved | Acceptance | Est. size |
|---|---|---|---|---|
| 1 | `feature/on-device-generation` | A model generates text on the emulator behind `ITextGenerator` | AC-6 detection only, part of AC-7 | ~200 lines |
| 2 | `feature/extraction-core` | Reliable parsing and grounding, tested, with CI | AC-1..5, AC-8 | ~300 lines |
| 3 | `feature/extraction-ui` | The user-facing feature and README | AC-1..3 on device, AC-6 guidance, AC-7, AC-9 | ~250 lines |

## Slice 1: on-device generation

- `Extraction.Core` with `ITextGenerator`.
- Model: build `Qwen/Qwen2.5-0.5B-Instruct` int4 CPU with the ONNX Runtime GenAI model builder into `models/` (not committed). Script the steps.
- `OnnxGenAiTextGenerator` in `src/App/Inference/`; model files pushed to app storage with `adb`.
- Check the Android packaging issue (onnxruntime-genai#2243): the APK must contain the Android `libonnxruntime.so`.
- Emulator RAM raised to 6 GB.
- **Spike limit: 45 minutes.** On failure, stop and report; the fallback in `CONSTITUTION.md` §7 needs the user's OK.
- TDD: missing-model detection is test-first. Native generation is verified on the emulator (documented exception, `CONSTITUTION.md` §8).

## Slice 2: extraction core and CI

- `ExtractionResult`, prompt builder, JSON parser, grounding check, `IExtractionService`.
- TDD, RED first: three examples, ungrounded value, surrounding text, invalid JSON, missing keys, null values, whole-word matching, cancellation.
- GitHub Actions on push and pull request: unit tests and Android build on Ubuntu with .NET 11.

## Slice 3: UI and README

- One page, `MainViewModel` with CommunityToolkit.Mvvm, DI registration.
- ViewModel tests first (blank input, busy state, failure message, missing model). The ViewModel lives in `Extraction.Core` so it is testable without MAUI (`CONSTITUTION.md` §4).
- README and `docs/ai-log.md`.

## Gates per slice

TDD, Manager, QA, Red Team, Code Review, commit. Outputs kept short; one round expected. Then a final stack review, and only then push.

## Needs the user's OK at the time

Creating the public GitHub repository and pushing; merging.

## Risks

| Risk | Mitigation |
|---|---|
| GenAI fails on Android | Slice 1 first, 45-minute limit |
| Model too slow or too large for the emulator | Smaller model, same seam |
| Process exceeds the time box | Short gate outputs; cut polish before cutting tests or README |
