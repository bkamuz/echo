#!/usr/bin/env python3
"""Export GigaAM-Multilingual-v2 (rnnt, e2e head) to Echo ORT bundle layout.

Requires: pip install gigaam[torch] onnx onnxruntime sentencepiece onnxruntime
  (see salute-developers/GigaAM and ai-sage/GigaAM-Multilingual-v2 model card)

Example:
  python scripts/export-gigaam-multilingual-v2-ort.py --out-dir artifacts/gigaam-multilingual-v2-ort
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

MODEL = "multilingual_v2_rnnt"
PREFIX = MODEL


def try_export_preprocessor(model, export_dir: Path, staged: Path) -> None:
    try:
        import torch
        import torch.onnx
    except ImportError:
        print("torch not available; skip preprocessor ONNX", file=sys.stderr)
        return

    pre = getattr(getattr(model, "model", None), "preprocessor", None)
    if pre is None:
        print("preprocessor module missing; skip preprocessor ONNX", file=sys.stderr)
        return

    wav = torch.zeros(1, 16000)
    length = torch.tensor([16000], dtype=torch.int64)
    out = staged / f"{PREFIX}_preprocessor.onnx"
    torch.onnx.export(
        pre,
        (wav, length),
        out,
        input_names=["waveforms", "waveforms_lens"],
        output_names=["features", "features_lens"],
        dynamic_axes={
            "waveforms": {1: "samples"},
            "waveforms_lens": {0: "batch"},
            "features": {2: "frames"},
            "features_lens": {0: "batch"},
        },
        opset_version=17,
        dynamo=False,
    )
    print(f"Wrote preprocessor ONNX: {out}")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-dir", type=Path, default=Path("artifacts") / "gigaam-multilingual-v2-ort")
    args = parser.parse_args()

    import gigaam  # type: ignore
    import numpy as np
    import onnx
    import onnxruntime as rt
    import sentencepiece
    from onnxruntime.quantization import QuantType, quantize_dynamic

    out_dir: Path = args.out_dir
    out_dir.mkdir(parents=True, exist_ok=True)
    work = out_dir / "work"
    work.mkdir(exist_ok=True)

    model = gigaam.load_model(MODEL, device="cpu")
    model.to_onnx(str(work))

    encoder_fp32 = work / f"{MODEL}_encoder.onnx"
    encoder_int8 = out_dir / f"{PREFIX}_encoder.int8.onnx"
    quantize_dynamic(
        str(encoder_fp32),
        str(encoder_int8),
        weight_type=QuantType.QInt8,
        op_types_to_quantize=["MatMul", "Gemm"],
    )

    advance_src = work / f"{MODEL}_advance.onnx"
    advance_dst = out_dir / f"{PREFIX}_advance.onnx"
    advance_dst.write_bytes(advance_src.read_bytes())

    pieces = sentencepiece.SentencePieceProcessor(
        model_file=str(work / f"{MODEL}_e2e_tokenizer.model")
    )
    size = pieces.get_piece_size()
    vocab_path = out_dir / f"{PREFIX}_e2e_vocab.txt"
    lines = [f"{pieces.id_to_piece(i)} {i}" for i in range(size)] + [f"<blk> {size}"]
    vocab_path.write_text("\n".join(lines) + "\n", encoding="utf-8")

    try_export_preprocessor(model, work, out_dir)

    rt.InferenceSession(str(encoder_int8), providers=["CPUExecutionProvider"])
    rt.InferenceSession(str(advance_dst), providers=["CPUExecutionProvider"])

    print("Exported files:")
    for path in sorted(out_dir.glob(f"{PREFIX}*")):
        print(f"  {path.name} ({path.stat().st_size // (1024 * 1024)} MB)")


if __name__ == "__main__":
    main()