#!/usr/bin/env python3
"""Export GigaAM-Multilingual-v2 ONNX bundle for Echo from Sber's official GigaAM package.

Source checkpoint: ``gigaam.load_model("multilingual_v2_rnnt")`` (HuggingFace ai-sage, MIT).
Preprocessor: ``torch.onnx.export(..., dynamo=True)`` with dynamic sample length.
"""
from __future__ import annotations

import argparse
import shutil
from pathlib import Path

MODEL = "multilingual_v2_rnnt"
PREFIX = "multilingual_v2_rnnt"


def export_preprocessor(model, out_path: Path) -> None:
    import torch
    from torch.export import Dim

    pre = model.preprocessor.eval().float()
    wav = torch.zeros(1, 16000)
    length = torch.tensor([16000], dtype=torch.long)
    torch.onnx.export(
        pre,
        (wav, length),
        out_path,
        dynamo=True,
        dynamic_shapes={
            "input_signal": {1: Dim("samples")},
            "length": {0: Dim("batch")},
        },
    )
    print(f"Wrote preprocessor ONNX: {out_path} ({out_path.stat().st_size / 1e3:.1f} KiB)")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-dir", type=Path, default=Path("artifacts") / "gigaam-multilingual-v2-ort")
    args = parser.parse_args()

    import gigaam  # type: ignore
    import sentencepiece
    import onnxruntime as rt
    from onnxruntime.quantization import QuantType, quantize_dynamic

    out_dir: Path = args.out_dir
    out_dir.mkdir(parents=True, exist_ok=True)
    work = out_dir / "work"
    if work.exists():
        shutil.rmtree(work)
    work.mkdir()

    print(f"Loading official GigaAM model {MODEL} …")
    model = gigaam.load_model(MODEL, device="cpu")

    print("Exporting encoder + advance …")
    model.to_onnx(str(work))

    encoder_fp32 = work / f"{MODEL}_encoder.onnx"
    if not encoder_fp32.is_file():
        encoder_fp32 = next(work.glob("*_encoder.onnx"))

    encoder_int8 = out_dir / f"{PREFIX}_encoder.int8.onnx"
    print("Quantizing encoder (MatMul/Gemm int8) …")
    quantize_dynamic(
        str(encoder_fp32),
        str(encoder_int8),
        weight_type=QuantType.QInt8,
        op_types_to_quantize=["MatMul", "Gemm"],
    )

    advance_src = work / f"{MODEL}_advance.onnx"
    if not advance_src.is_file():
        advance_src = next(work.glob("*_advance.onnx"))
    advance_dst = out_dir / f"{PREFIX}_advance.onnx"
    shutil.copy2(advance_src, advance_dst)

    tok_model = work / f"{MODEL}_e2e_tokenizer.model"
    if not tok_model.is_file():
        tok_model = next(work.glob("*_e2e_tokenizer.model"))
    pieces = sentencepiece.SentencePieceProcessor(model_file=str(tok_model))
    size = pieces.get_piece_size()
    vocab_path = out_dir / f"{PREFIX}_e2e_vocab.txt"
    lines = [f"{pieces.id_to_piece(i)} {i}" for i in range(size)] + [f"<blk> {size}"]
    vocab_path.write_text("\n".join(lines) + "\n", encoding="utf-8")

    export_preprocessor(model, out_dir / f"{PREFIX}_preprocessor.onnx")

    preproc = out_dir / f"{PREFIX}_preprocessor.onnx"
    preproc_data = out_dir / f"{PREFIX}_preprocessor.onnx.data"
    if not preproc_data.is_file():
        raise FileNotFoundError(
            f"Preprocessor external weights missing ({preproc_data.name}). "
            "Re-export with dynamo=True directly to the release filename."
        )

    for path in (encoder_int8, advance_dst, preproc):
        rt.InferenceSession(str(path), providers=["CPUExecutionProvider"])

    total = 0
    print("Exported files:")
    for path in sorted(out_dir.glob(f"{PREFIX}*")):
        if path.is_file():
            nbytes = path.stat().st_size
            total += nbytes
            print(f"  {path.name}: {nbytes / 1e6:.2f} MB")
    print(f"  TOTAL: {total / 1e6:.2f} MB")


if __name__ == "__main__":
    main()