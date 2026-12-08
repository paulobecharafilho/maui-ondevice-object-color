# Video outline (2 to 4 minutes)

Before recording: emulator running, model pushed, **airplane mode on**, app freshly opened.

## 1. Demo (about 60 s)
- Show the airplane icon.
- "I want a blue square": the first run also loads the model, so point at the progress indicator.
- "I want a brown car", then "I want a car": the color stays empty.
- "I need a new laptop": object `laptop`, color empty (`new` is not a color). "hello there": not understood.
- Show a failure: "Show me the black shoes" gives object `black shoes` and no color; "She wants a pale pink scarf" gives `scarf` / `pink`: the "pale" is lost.

## 2. Choices (about 60 s)
- Qwen2.5 0.5B, int4, CPU, ONNX Runtime GenAI. Small, permissive license, no other model compared.
- `App` depends on `Extraction.Core`; the core has no MAUI or ONNX reference, so it is testable anywhere.
- `ITextGenerator` is the only runtime seam: show the interface and its registration.
- Telemetry and network permissions removed; a script checks the APK.

## 3. Parsing and failures (about 45 s)
- Untrusted output: first valid JSON object, then whole-word grounding, then a known-color check.
- Never guess: an invented color is dropped.
- Not understood, model missing and runtime error each show a message.
- Tests use a fake generator: they prove the handling, not the model.
- Real model score: tuning 20 to 27 of 35; held-out 8 to only 11 of 20, still 2 wrong colors. Some objects got worse.

## 4. Left out (about 20 s)
- In-app model download, cancel button, UI tests, physical device, better accuracy and a larger evaluation.
- Say whether CI has run by the time of recording.

## 5. AI use (about 30 s)
- Claude Code wrote most of it, from a constitution and spec, in three reviewed slices.
- Where it was wrong: telemetry enabled by the package, ignored manifest removals, truncated model push, last-token bug, and tests with a fake model that hid wrong colors.
- Add your own view: what you decided, checked or would do differently.
