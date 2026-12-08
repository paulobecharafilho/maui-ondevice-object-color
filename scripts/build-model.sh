#!/usr/bin/env bash
# Builds Qwen2.5-0.5B-Instruct (int4, CPU) for ONNX Runtime GenAI into models/ (git-ignored).
# Needs uv and Python 3.12. Downloads about 1 GB of weights plus the Python packages.
set -euo pipefail

MODEL_ID="Qwen/Qwen2.5-0.5B-Instruct"
REVISION="7ae557604adf67be50417f59c2c2f167def9a775"

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VENV="$ROOT/models/.venv"
SOURCE="$ROOT/models/source"
OUTPUT="$ROOT/models/qwen2.5-0.5b-instruct-int4"

# Neither the runtime nor the Hugging Face client needs to report usage.
export ORT_DISABLE_TELEMETRY=1 HF_HUB_DISABLE_TELEMETRY=1

uv venv --allow-existing --python 3.12 "$VENV"
uv pip install --python "$VENV/bin/python" \
    "onnxruntime-genai==0.20.0" "onnxruntime==1.32.0" "torch==2.15.0" "transformers==5.27.0" \
    "onnx==1.23.2" "onnx-ir==1.2.0"

"$VENV/bin/hf" download "$MODEL_ID" --revision "$REVISION" --local-dir "$SOURCE" \
    config.json generation_config.json merges.txt model.safetensors \
    tokenizer.json tokenizer_config.json vocab.json LICENSE

"$VENV/bin/python" -I -m onnxruntime_genai.models.builder \
    -i "$SOURCE" -o "$OUTPUT" -p int4 -e cpu -c "$ROOT/models/cache"

uv pip freeze --python "$VENV/bin/python" > "$ROOT/models/build-versions.txt"
echo "Model written to $OUTPUT"
