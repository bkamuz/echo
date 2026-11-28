#!/usr/bin/env python3
"""Compare PyTorch e2e transcribe vs Echo C# GigaAmV2OrtCheck on WAV clips."""
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import time
from pathlib import Path


def pytorch_e2e(wav: Path, lang: str | None) -> tuple[str, float]:
    import gigaam  # type: ignore

    model = gigaam.load_model("multilingual_v2_rnnt", device="cpu")
    t0 = time.perf_counter()
    result = model.transcribe(str(wav), language=lang)
    elapsed = time.perf_counter() - t0
    return str(result["e2e"].text).strip(), elapsed


def csharp_ort(check_exe: Path, wav: Path, lang: str, model_dir: Path) -> tuple[str, float]:
    t0 = time.perf_counter()
    env = os.environ.copy()
    dotnet_root = Path.home() / ".dotnet"
    env.setdefault("DOTNET_ROOT", str(dotnet_root))
    env["PATH"] = f"{dotnet_root}:{env.get('PATH', '')}"
    proc = subprocess.run(
        [str(check_exe), str(wav), lang, str(model_dir)],
        check=True,
        capture_output=True,
        text=True,
        env=env,
    )
    elapsed = time.perf_counter() - t0
    err = proc.stderr or ""
    cs_ms = None
    for line in err.splitlines():
        if line.startswith("elapsed_ms="):
            cs_ms = int(line.split("=", 1)[1])
    return proc.stdout.strip(), (cs_ms / 1000.0 if cs_ms else elapsed)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--model-dir", type=Path, required=True)
    parser.add_argument("--samples-dir", type=Path, required=True)
    parser.add_argument("--dotnet-check", type=Path, required=True)
    args = parser.parse_args()

    cases = [
        ("ru", "ru.wav", "ru"),
        ("en", "en.wav", "en"),
        ("mixed_auto", "mixed.wav", "auto"),
    ]
    report = []
    for case_id, fname, lang in cases:
        wav = args.samples_dir / fname
        if not wav.is_file():
            print(f"skip missing {wav}", file=sys.stderr)
            continue
        hint = None if lang == "auto" else lang
        py_text, py_sec = pytorch_e2e(wav, hint)
        cs_text, cs_sec = csharp_ort(args.dotnet_check, wav, lang, args.model_dir)
        report.append(
            {
                "case": case_id,
                "lang": lang,
                "wav": str(wav),
                "pytorch_e2e": py_text,
                "pytorch_sec": round(py_sec, 3),
                "echo_csharp": cs_text,
                "echo_sec": round(cs_sec, 3),
                "exact_match": py_text == cs_text,
            }
        )

    print(json.dumps(report, ensure_ascii=False, indent=2))
    if not all(r["exact_match"] for r in report):
        sys.exit(1)


if __name__ == "__main__":
    main()