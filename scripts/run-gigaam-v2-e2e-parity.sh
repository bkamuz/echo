#!/usr/bin/env bash
# End-to-end parity: PyTorch transcribe e2e vs Echo C# ORT pipeline.
set -euo pipefail
REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
MODEL_DIR="${MODEL_DIR:-$REPO_ROOT/artifacts/gigaam-multilingual-v2-ort}"
SAMPLES_DIR="${SAMPLES_DIR:-$REPO_ROOT/artifacts/gigaam-v2-samples}"
export PATH="${HOME}/.dotnet:${PATH:-}"

mkdir -p "$SAMPLES_DIR"

gen_sample() {
  local lang=$1
  local text=$2
  local out=$3
  if command -v espeak-ng &>/dev/null; then
    espeak-ng -v "$lang" -w "$out" "$text"
  else
  python3 - "$out" "$text" <<'PY'
import sys, wave, struct, math
out, text = sys.argv[1], sys.argv[2]
sr = 16000
duration = max(1.5, min(6.0, 0.08 * len(text)))
samples = int(sr * duration)
with wave.open(out, "w") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(sr)
    for i in range(samples):
        val = int(8000 * math.sin(2 * math.pi * 440 * i / sr))
        w.writeframes(struct.pack("<h", val))
PY
  fi
}

gen_sample ru "Добрый день, это проверка распознавания речи на русском языке." "$SAMPLES_DIR/ru.wav"
gen_sample en "Good afternoon, this is a speech recognition test in English." "$SAMPLES_DIR/en.wav"
# Mixed clip: ru then en
sox - "$SAMPLES_DIR/mixed.wav" 2>/dev/null || true
if command -v sox &>/dev/null; then
  sox "$SAMPLES_DIR/ru.wav" "$SAMPLES_DIR/en.wav" "$SAMPLES_DIR/mixed.wav"
else
  cp "$SAMPLES_DIR/ru.wav" "$SAMPLES_DIR/mixed.wav"
fi

dotnet build "$REPO_ROOT/tools/GigaAmV2OrtCheck/GigaAmV2OrtCheck.csproj" -c Release -v q

python3 "$REPO_ROOT/scripts/compare-gigaam-v2-e2e-cs.py" \
  --model-dir "$MODEL_DIR" \
  --samples-dir "$SAMPLES_DIR" \
  --dotnet-check "$REPO_ROOT/tools/GigaAmV2OrtCheck/bin/Release/net10.0/GigaAmV2OrtCheck"