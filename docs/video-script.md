# Video outline (2 to 4 minutes)

Before recording: emulator running, model pushed, **airplane mode on**, app freshly opened.

## 1. Demo (about 60 s)
- Show the airplane icon.
- "I want a blue square": the first run also loads the model, so point at the progress indicator.
- "I want a brown car", then "I want a car": the color stays empty.
- "hello there": show that it fails, returning `hello` and `there`. Grounding is not understanding.

## 2. Choices (about 60 s)
- Qwen2.5 0.5B, int4, CPU, ONNX Runtime GenAI. Small, permissive license, no other model compared.
- `App` depends on `Extraction.Core`; the core has no MAUI or ONNX reference, so it is testable anywhere.
- `ITextGenerator` is the only runtime seam: show the interface and its registration.
- Telemetry and network permissions removed; a script checks the APK.

## 3. Parsing and failures (about 45 s)
- Untrusted output: first valid JSON object, then whole-word grounding.
- Never guess: an invented color is dropped.
- Not understood, model missing and runtime error each show a message.
- Tests use a fake generator: they prove the handling, not the model.

## 4. Left out (about 20 s)
- In-app model download, cancel button, UI tests, physical device, accuracy measurement.
- Say whether CI has run by the time of recording.

## 5. AI use (about 30 s)
- Claude Code wrote most of it, from a constitution and spec, in three reviewed slices.
- Where it was wrong: telemetry enabled by the package, ignored manifest removals, truncated model push, last-token bug.
- Add your own view: what you decided, checked or would do differently.
