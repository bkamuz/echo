#!/usr/bin/env bash
# Publish exported GigaAM Multilingual-v2 ORT bundle to bkamuz/echo (prerelease, not latest).
set -euo pipefail
REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ARTIFACTS_DIR="${1:-$REPO_ROOT/artifacts/gigaam-multilingual-v2-ort}"
TAG="${TAG:-gigaam-multilingual-v2-ort}"
REPO="${REPO:-bkamuz/echo}"

required=(
  multilingual_v2_rnnt_encoder.int8.onnx
  multilingual_v2_rnnt_advance.onnx
  multilingual_v2_rnnt_e2e_vocab.txt
  multilingual_v2_rnnt_preprocessor.onnx
  multilingual_v2_rnnt_preprocessor.onnx.data
)
for name in "${required[@]}"; do
  [[ -f "$ARTIFACTS_DIR/$name" ]] || { echo "Missing: $ARTIFACTS_DIR/$name" >&2; exit 1; }
done

notes="ONNX Runtime bundle for GigaAM-Multilingual-v2 (RNN-T e2e head, 21 languages).
Source: ai-sage/GigaAM-Multilingual-v2 revision rnnt (MIT).
Exported via scripts/export-gigaam-multilingual-v2-ort.py."

assets=()
for name in "${required[@]}"; do
  assets+=("$ARTIFACTS_DIR/$name")
done

if gh release view "$TAG" --repo "$REPO" &>/dev/null; then
  echo "Uploading assets to existing release $TAG"
  gh release upload "$TAG" "${assets[@]}" --repo "$REPO" --clobber
else
  echo "Creating prerelease $TAG"
  gh release create "$TAG" "${assets[@]}" \
    --repo "$REPO" \
    --title "GigaAM Multilingual v2 ORT (e2e)" \
    --notes "$notes" \
    --prerelease
fi

echo "https://github.com/$REPO/releases/tag/$TAG"