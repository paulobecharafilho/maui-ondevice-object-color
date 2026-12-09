# Spec: object and color extraction

## Why

Take-home challenge: show a project set up from scratch with a small language model running on a mobile device.

## What

The user types a short English sentence. The app shows two fields, **object** and **color**, extracted by a model running on the device.

## Goals

- Extraction works offline on an Android emulator.
- A missing field stays empty. The app never guesses.
- A newcomer can run the project by following the README.

## Non-goals

Anything listed as out of scope in `CONSTITUTION.md` §1, plus non-English input and multiple objects per sentence.

## Functional requirements

| ID | Requirement |
|---|---|
| FR-1 | The user can type a sentence and trigger extraction. |
| FR-2 | Results appear in separate `object` and `color` fields. |
| FR-3 | A field not present in the sentence is shown empty. |
| FR-4 | A value that does not occur in the sentence is never shown. |
| FR-5 | If the sentence or the model answer cannot be understood, both fields are empty and a message says so. |
| FR-6 | Extraction is not available for blank input or while another extraction is running. |
| FR-7 | While the model loads or runs, the UI stays responsive and shows progress. |
| FR-8 | If the model files are missing, the app explains how to provide them instead of crashing. |
| FR-9 | No network call is made for extraction. |
| FR-10 | The color field shows only text that ends in a known color name. |

## Acceptance criteria

| ID | Given | Then | Verified by |
|---|---|---|---|
| AC-1 | "I want a blue square" | object `square`, color `blue` | unit test and emulator |
| AC-2 | "I want a brown car" | object `car`, color `brown` | unit test and emulator |
| AC-3 | "I want a car" | object `car`, color empty | unit test and emulator |
| AC-4 | Model returns a color not in the sentence | color empty | unit test |
| AC-5 | Model returns malformed text | both empty, message shown | unit test |
| AC-6 | Model files absent | guidance shown, no crash | emulator |
| AC-7 | Airplane mode | AC-1 still works | emulator |
| AC-8 | Push or pull request | CI runs tests and an Android build | GitHub Actions |
| AC-9 | Public repository | README covers running, model download, runtime switching, left out and next steps, AI usage; no weights committed | review |

Unit tests for AC-1 to AC-3 use a fake generator: they prove parsing and grounding, not model quality. Model quality is checked on the emulator and with `eval/run.cs`.

## Known limitations

- The grounding check rejects synonyms or corrected spellings the model might produce.
- Unlisted or invented colors are left empty. Words before the color name are not checked, and the model may drop them ("dark blue" shown as "blue").
- Only the color is checked against a list. The object can be wrong: empty, a color, or color and object together.
- Sentences over 500 characters (after trimming) are not understood.
- Hyphens and apostrophes separate words, so `car` is found in `car-pet`.

## Open questions

None blocking. The final model is confirmed by the device spike.
