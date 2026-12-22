#!/usr/bin/env python3
"""Command line entry point for Kore Live headless separation and metadata."""

from __future__ import annotations

import argparse
import json
import sys

import kore_core


def _print(data: object) -> None:
    print(json.dumps(data, ensure_ascii=False, indent=2))


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(prog="kore-cli", description="Kore Live headless CLI (Windows x64)")
    parser.add_argument("--dll", default=None, help="Path to separatit_native.dll (or set KORE_NATIVE_DLL)")
    parser.add_argument("--models-dir", default=None, help="Directory with models.json and weights (or set KORE_MODELS_DIR)")
    parser.add_argument("--version", action="version", version=f"%(prog)s {kore_core.VERSION}")
    sub = parser.add_subparsers(dest="command", required=True)

    sub.add_parser("models", help="List available separation models")

    info = sub.add_parser("model-info", help="Show model metadata, files and checksums")
    info.add_argument("model", help="Model name or GGUF filename, e.g. 7stems or Erhu")

    lic = sub.add_parser("license", help="Show code and model license summary")
    lic.add_argument("--language", default="zh-Hans", choices=kore_core.LICENSE_LANGUAGES)
    lic.add_argument("--full", action="store_true", help="Include the full model license text")

    sep = sub.add_parser("separate", help="Separate a WAV file into stems (runs in real time)")
    sep.add_argument("input", help="Input WAV (mono/stereo; resampled to 48 kHz if needed)")
    sep.add_argument("output_dir", help="Output directory for stem WAV files")
    sep.add_argument("--model", default="7stems", help="Model name or GGUF filename (default: 7stems)")
    sep.add_argument("--engine", choices=("gpu", "cpu"), default="gpu", help="Inference engine (default: gpu)")
    sep.add_argument("--format", choices=("wav32f", "wav16"), default="wav32f", help="Output WAV format (default: wav32f)")
    sep.add_argument("--overwrite", action="store_true", help="Overwrite existing stem files")
    sep.add_argument("--accept-model-license", action="store_true",
                     help="Confirm you have read and agree to the Kore Community Model License 1.0")

    args = parser.parse_args(argv)
    try:
        if args.command == "models":
            models_dir = kore_core.find_models_dir(args.models_dir)
            _print(kore_core.list_models(models_dir))
        elif args.command == "model-info":
            models_dir = kore_core.find_models_dir(args.models_dir)
            _print(kore_core.get_model_info(models_dir, args.model))
        elif args.command == "license":
            _print(kore_core.get_license_info(args.language, include_full_text=args.full))
        elif args.command == "separate":
            _print(kore_core.separate_file(
                args.input, args.output_dir, model=args.model, engine=args.engine,
                fmt=args.format, overwrite=args.overwrite,
                accept_model_license=args.accept_model_license,
                dll_path=args.dll, models_dir=args.models_dir,
            ))
    except kore_core.KoreError as exc:
        print(json.dumps({"ok": False, "error": str(exc)}, ensure_ascii=False), file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
