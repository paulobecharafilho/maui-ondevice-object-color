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
- Structure, on purpose: show `Features/Ai/`. Clean Architecture with MVVM, dependencies pointing inward, interfaces between layers. It is how I like to structure a project.
- Its cost: more folders and types than one feature needs. Its benefit: a new feature is a new folder under `Features/` with the same shape.
- `ITextGenerator` is the only runtime seam: show the interface and `RegisterProviders`.
- Telemetry and network permissions removed; a script checks the APK.

## 3. Parsing and failures (about 45 s)
- Untrusted output: first valid JSON object, then whole-word grounding, then a known-color check.
- Never guess: an invented color is dropped.
- Not understood, model missing and runtime error each show a message.
- Tests use a fake generator: they prove the handling, not the model.
- Real model score: tuning 20 to 27 of 35; held-out 8 to only 11 of 20, still 2 wrong colors. Some objects got worse.

## 4. Left out (about 30 s)
- In-app model download, cancel button, UI tests, physical device, better accuracy and a larger evaluation.
- Next: structured output (JSON schema) to enforce the answer format; the Android package appears to lack it. It would not make the values right.
- CI: unit tests and the Android build have passed on pull requests (check again before recording).

## 5. AI use (about 30 s)
- Claude Code wrote most of it, from a constitution and spec, in reviewed slices.
- I rejected its first structure (a separate core project) and asked for feature folders.
- Where it was wrong: telemetry enabled by the package, ignored manifest removals, truncated model push, last-token bug, and tests with a fake model that hid wrong colors.
- Add your own view: what you decided, checked or would do differently.
