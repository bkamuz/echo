#!/usr/bin/env python3
"""Compare GigaAM-Milingual-v2 PyTorch e2e vs ONNX infer_onnx (Echo ORT parity target).

Usage:
  python scripts/compare-gigaam-v2-ort.py --wav sample.wav --lang ru \\
      --onnx-dir artifacts/gigaam-multilingual-v2-ort

Echo's C# pipeline should match ``infer_onnx`` for the same ONNX bundle (e2e head).
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path


def python_transcribe(wav: Path, lang: str | None) -> str:
    from transformers import AutoModel  # type: ignore

    model = AutoModel.from_pretrained(
        "ai-sage/GigaAM-Multilingual-v2",
        revision="rnnt",
        trust_remote_code=True,
        language=lang or "auto",
    ).eval()
    result = model.transcribe(str(wav), language=lang)
    return str(result["e2e"].text).strip()


def onnx_infer(wav: Path, lang: str | None, onnx_dir: Path) -> str:
    from transformers import AutoModel  # type: ignore

    model = AutoModel.from_pretrained(
        "ai-sage/GigaAM-Multilingual-v2",
        revision="rnnt",
        trust_remote_code=True,
        language=lang or "auto",
    ).eval()
    sessions, cfg = model.load_onnx(str(onnx_dir), model.model.cfg.model_name)
    head = cfg.onnx_fc[0]
    out = model.infer_onnx(str(wav), cfg, sessions, language=lang)
    if isinstance(out, dict):
        return str(out[head][0]).strip()
    return str(out).strip()


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--wav", type=Path, required=True)
    parser.add_argument("--lang", default="auto")
    parser.add_argument("--onnx-dir", type=Path, default=Path("artifacts/gigaam-multilingual-v2-ort"))
    args = parser.parse_args()

    lang = None if args.lang == "auto" else args.lang
    pytorch = python_transcribe(args.wav, lang)
    onnx = onnx_infer(args.wav, lang, args.onnx_dir)
    match = pytorch == onnx
    report = {"pytorch_e2e": pytorch, "onnx_infer_e2e": onnx, "exact_match": match}
    print(json.dumps(report, ensure_ascii=False, indent=2))
    sys.exit(0 if match else 1)


if __name__ == "__main__":
    main()