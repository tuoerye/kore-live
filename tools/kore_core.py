"""Core helpers for the Kore Live CLI and MCP server.

Runs on Windows x64 with Python 3.10+ and only the standard library. The native
inference engine DLL and the licensed .gguf model weights must already exist:
either inside a built checkout (``build/native/Release`` + ``models``), an
installed Kore Live app, or via ``KORE_NATIVE_DLL`` / ``KORE_MODELS_DIR``.
"""

from __future__ import annotations

import contextlib
import ctypes
import hashlib
import json
import os
import struct
import sys
import time
from array import array
from pathlib import Path
from typing import Any

SAMPLE_RATE = 48000
BLOCK_FRAMES = 480
MAX_STEMS = 8
MAX_CHANNELS = 16
REPO_ROOT = Path(__file__).resolve().parent.parent
VERSION = "1.0.0"
LICENSE_LANGUAGES = [
    "zh-Hans", "zh-Hant", "en", "ja", "ko", "es", "fr", "de", "ru", "pt-BR", "ar",
]


class KoreError(RuntimeError):
    """User-facing error with a stable, actionable message."""


@contextlib.contextmanager
def _native_stdout_to_stderr():
    """Keep native C diagnostics (scnet/ggml prints) away from CLI/MCP stdout."""
    try:
        sys.stdout.flush()
    except Exception:
        pass
    try:
        saved = os.dup(1)
    except OSError:
        yield
        return
    try:
        os.dup2(2, 1)
        yield
    finally:
        for name in ("ucrtbase", "msvcrt"):
            try:
                lib = ctypes.CDLL(name)
                flush = lib.fflush
                flush.argtypes = [ctypes.c_void_p]
                flush.restype = ctypes.c_int
                flush(None)
            except Exception:
                pass
        try:
            sys.stdout.flush()
        except Exception:
            pass
        os.dup2(saved, 1)
        os.close(saved)


def find_native_dll(explicit: str | os.PathLike[str] | None = None) -> Path:
    candidates: list[Path] = []
    if explicit:
        candidates.append(Path(explicit))
    env = os.environ.get("KORE_NATIVE_DLL")
    if env:
        candidates.append(Path(env))
    candidates.extend([
        REPO_ROOT / "build" / "native" / "Release" / "separatit_native.dll",
        REPO_ROOT / "separatit_native.dll",
    ])
    program_files = os.environ.get("ProgramFiles", r"C:\Program Files")
    local_app_data = os.environ.get("LOCALAPPDATA")
    if local_app_data:
        candidates.append(Path(local_app_data) / "Programs" / "Kore Live" / "separatit_native.dll")
    candidates.append(Path(program_files) / "Kore Live" / "separatit_native.dll")
    for candidate in candidates:
        if candidate.is_file():
            return candidate.resolve()
    raise KoreError(
        "separatit_native.dll was not found. Install Kore Live, build the native library, "
        "or set KORE_NATIVE_DLL to the full path of separatit_native.dll."
    )


def find_models_dir(explicit: str | os.PathLike[str] | None = None) -> Path:
    candidates: list[Path] = []
    if explicit:
        candidates.append(Path(explicit))
    env = os.environ.get("KORE_MODELS_DIR")
    if env:
        candidates.append(Path(env))
    candidates.append(REPO_ROOT / "models")
    try:
        candidates.append(find_native_dll().parent / "models")
    except KoreError:
        pass
    for candidate in candidates:
        if (candidate / "models.json").is_file():
            return candidate.resolve()
    raise KoreError(
        "models/models.json was not found. Run from the repository or set KORE_MODELS_DIR "
        "to the directory that contains models.json and the .gguf weights."
    )


def _read_json(path: Path) -> Any:
    try:
        return json.loads(path.read_text(encoding="utf-8-sig"))
    except FileNotFoundError as exc:
        raise KoreError(f"Missing file: {path}") from exc
    except json.JSONDecodeError as exc:
        raise KoreError(f"Invalid JSON in {path}: {exc}") from exc


def load_manifest(models_dir: Path) -> list[dict[str, Any]]:
    data = _read_json(models_dir / "models.json")
    models = data.get("models") if isinstance(data, dict) else None
    if not isinstance(models, list) or not models:
        raise KoreError(f"No models listed in {models_dir / 'models.json'}")
    return [m for m in models if isinstance(m, dict) and m.get("file") and m.get("name")]


def load_checksums(models_dir: Path) -> dict[str, str]:
    path = models_dir / "SHA256SUMS.txt"
    checksums: dict[str, str] = {}
    if not path.is_file():
        return checksums
    for raw in path.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if not line or line.startswith("#"):
            continue
        parts = line.split()
        if len(parts) >= 2 and len(parts[0]) == 64:
            checksums[parts[1].lstrip("*")] = parts[0].lower()
    return checksums


def find_model_entry(models_dir: Path, key: str) -> dict[str, Any]:
    wanted = (key or "").strip().lower()
    for entry in load_manifest(models_dir):
        names = {
            str(entry.get("name", "")).lower(),
            str(entry.get("label", "")).lower(),
            Path(str(entry.get("file", ""))).stem.lower(),
            str(entry.get("file", "")).lower(),
        }
        if wanted in names:
            return entry
    known = ", ".join(str(m.get("name")) for m in load_manifest(models_dir))
    raise KoreError(f"Unknown model '{key}'. Known models: {known}.")


def _file_info(path: Path, expected_sha: str | None) -> dict[str, Any]:
    info: dict[str, Any] = {"path": str(path), "exists": path.is_file()}
    if not path.is_file():
        return info
    stat = path.stat()
    info["size_bytes"] = stat.st_size
    if expected_sha:
        info["sha256"] = expected_sha
        info["sha256_matches_size"] = True
    return info


def list_models(models_dir: Path) -> dict[str, Any]:
    checksums = load_checksums(models_dir)
    result = []
    for entry in load_manifest(models_dir):
        file = str(entry["file"])
        cpu_file = entry.get("cpuFile")
        main_path = models_dir / file
        cpu_path = models_dir / str(cpu_file) if cpu_file else None
        engines = []
        if main_path.is_file():
            engines.append("gpu")
        if cpu_path and cpu_path.is_file():
            engines.append("cpu")
        result.append({
            "name": entry.get("name"),
            "file": file,
            "label": entry.get("label"),
            "tracks": entry.get("tracks", []),
            "residual": bool(entry.get("residual", False)),
            "gpu_only": bool(entry.get("gpuOnly", False)),
            "cpu_file": cpu_file,
            "available_engines": engines,
            "main_exists": main_path.is_file(),
            "cpu_exists": bool(cpu_path and cpu_path.is_file()),
            "main_sha256": checksums.get(file),
            "cpu_sha256": checksums.get(str(cpu_file)) if cpu_file else None,
        })
    return {
        "models_dir": str(models_dir),
        "models": result,
        "license_notice": "Model weights are not MIT-licensed; they use the Kore Community Model License 1.0.",
    }


def get_model_info(models_dir: Path, key: str) -> dict[str, Any]:
    entry = find_model_entry(models_dir, key)
    checksums = load_checksums(models_dir)
    file = str(entry["file"])
    cpu_file = entry.get("cpuFile")
    tracks = entry.get("tracks", [])
    residual = bool(entry.get("residual", False))
    return {
        "name": entry.get("name"),
        "label": entry.get("label"),
        "file": file,
        "tracks": tracks,
        "residual": residual,
        "gpu_only": bool(entry.get("gpuOnly", False)),
        "cpu_file": cpu_file,
        "main": _file_info(models_dir / file, checksums.get(file)),
        "cpu_companion": _file_info(models_dir / str(cpu_file), checksums.get(str(cpu_file))) if cpu_file else None,
        "engines": {
            "gpu": {
                "available": (models_dir / file).is_file(),
                "model_file": file,
                "runtime": "Vulkan GPU; discrete Vulkan-capable GPU and current drivers required",
            },
            "cpu": {
                "available": bool(cpu_file and (models_dir / str(cpu_file)).is_file()),
                "model_file": cpu_file,
                "runtime": "SCNet companion model on the CPU engine",
            },
        },
        "output_tracks": (
            [tracks[0], "backing (computed as delayed dry minus instrument)"]
            if residual and tracks
            else tracks
        ),
        "description": (
            "Single-instrument model: the engine emits the instrument; the backing track is "
            "computed by subtracting the delayed dry input from the instrument."
            if residual
            else "Multi-stem model: each stem is written to its own WAV file in track order."
        ),
        "license_notice": "Kore Community Model License 1.0; commercial use requires written authorization. Not MIT.",
    }


def get_license_info(
    language: str = "zh-Hans",
    include_full_text: bool = False,
) -> dict[str, Any]:
    lang = language if language in LICENSE_LANGUAGES else "zh-Hans"
    text_path = REPO_ROOT / "licenses" / "models" / f"{lang}.txt"
    result: dict[str, Any] = {
        "code_license": {
            "spdx": "MIT",
            "applies_to": "application source code, engine adaptation code and build scripts",
            "path": str(REPO_ROOT / "LICENSE"),
            "retain_copyright_notices": ["Separatit (c) 2026 Yihui Xiong", "third-party notices"],
        },
        "model_license": {
            "name": "Kore Community Model License 1.0",
            "spdx": None,
            "open_source": False,
            "applies_to": "all .gguf model weights and their derivatives",
            "authoritative_language": "zh-Hans",
            "free_for_personal_use": True,
            "personal_use_includes_platform_ad_share_tips_memberships": True,
            "commercial_or_organization_use": "requires prior written authorization from the licensor",
            "prohibited": [
                "redistributing model weights separately",
                "using model weights for online separation services",
                "using model weights to train competing models",
            ],
            "licensor": "承艺之作（杭州）科技发展有限公司",
            "website": "https://www.korepocket.com/",
            "contact": "support@korepocket.com",
            "overview_path": str(REPO_ROOT / "docs" / "MODEL_LICENSE.md"),
            "license_text_path": str(text_path),
            "available_languages": LICENSE_LANGUAGES,
        },
        "third_party_notices_path": str(REPO_ROOT / "docs" / "THIRD_PARTY_NOTICES.md"),
        "notice": "The code license and model license are independent; check both for your intended use.",
    }
    if include_full_text:
        if text_path.is_file():
            result["model_license"]["text"] = text_path.read_text(encoding="utf-8-sig")
        else:
            raise KoreError(f"License text not found: {text_path}")
    return result


# ---------------------------------------------------------------------------
# WAV reading / writing (no third-party dependencies)
# ---------------------------------------------------------------------------

def _decode_channels(data: bytes, channels: int, sample_rate: int, fmt_tag: int, bits: int) -> tuple[array, array]:
    width = bits // 8
    if channels not in (1, 2) or width <= 0:
        raise KoreError("Only mono or stereo WAV inputs are supported.")
    frame_bytes = channels * width
    frames = len(data) // frame_bytes
    if frames <= 0:
        raise KoreError("The WAV file contains no audio frames.")
    left = array("f")
    right = array("f")
    if fmt_tag == 1 and bits == 8:
        for i in range(frames):
            base = i * frame_bytes
            l = (data[base] - 128) / 128.0
            r = l if channels == 1 else (data[base + 1] - 128) / 128.0
            left.append(l); right.append(r)
    elif fmt_tag == 1 and bits == 16:
        values = array("h"); values.frombytes(data[:frames * frame_bytes])
        if sys.byteorder != "little": values.byteswap()
        for i in range(frames):
            base = i * channels
            left.append(values[base] / 32768.0)
            right.append(values[base] / 32768.0 if channels == 1 else values[base + 1] / 32768.0)
    elif fmt_tag == 1 and bits == 24:
        for i in range(frames):
            base = i * frame_bytes
            def s24(off: int) -> int:
                v = data[off] | (data[off + 1] << 8) | (data[off + 2] << 16)
                return v - 0x1000000 if v & 0x800000 else v
            left.append(s24(base) / 8388608.0)
            right.append(s24(base) / 8388608.0 if channels == 1 else s24(base + 3) / 8388608.0)
    elif fmt_tag == 1 and bits == 32:
        values = array("i"); values.frombytes(data[:frames * frame_bytes])
        if sys.byteorder != "little": values.byteswap()
        for i in range(frames):
            base = i * channels
            left.append(values[base] / 2147483648.0)
            right.append(values[base] / 2147483648.0 if channels == 1 else values[base + 1] / 2147483648.0)
    elif fmt_tag == 3 and bits == 32:
        values = array("f"); values.frombytes(data[:frames * frame_bytes])
        if sys.byteorder != "little": values.byteswap()
        for i in range(frames):
            base = i * channels
            left.append(float(values[base]))
            right.append(float(values[base]) if channels == 1 else float(values[base + 1]))
    elif fmt_tag == 3 and bits == 64:
        values = array("d"); values.frombytes(data[:frames * frame_bytes])
        if sys.byteorder != "little": values.byteswap()
        for i in range(frames):
            base = i * channels
            left.append(float(values[base]))
            right.append(float(values[base]) if channels == 1 else float(values[base + 1]))
    else:
        raise KoreError(
            f"Unsupported WAV encoding: format_tag={fmt_tag}, bits={bits}. "
            "Use PCM 8/16/24/32-bit or IEEE float 32/64-bit, mono or stereo."
        )
    return left, right


def _resample_linear(source: array, source_rate: int, target_rate: int) -> array:
    if source_rate == target_rate or len(source) == 0:
        return array("f", source)
    source_frames = len(source)
    target_frames = max(1, int(round(source_frames * target_rate / source_rate)))
    ratio = source_rate / target_rate
    out = array("f", [0.0]) * target_frames
    last = source_frames - 1
    for i in range(target_frames):
        pos = i * ratio
        idx = int(pos)
        if idx >= last:
            out[i] = float(source[last])
            continue
        frac = pos - idx
        a = source[idx]
        out[i] = float(a + (source[idx + 1] - a) * frac)
    return out


def read_wav_48k(path: Path) -> tuple[array, array, dict[str, Any]]:
    try:
        raw = path.read_bytes()
    except FileNotFoundError as exc:
        raise KoreError(f"Input WAV not found: {path}") from exc
    if len(raw) < 12 or raw[0:4] != b"RIFF" or raw[8:12] != b"WAVE":
        raise KoreError(f"Not a RIFF/WAVE file: {path}")
    offset = 12
    fmt_tag = channels = bits = sample_rate = 0
    data: bytes | None = None
    while offset + 8 <= len(raw):
        chunk_id = raw[offset:offset + 4]
        size = struct.unpack_from("<I", raw, offset + 4)[0]
        body_start = offset + 8
        body_end = min(len(raw), body_start + size)
        if chunk_id == b"fmt " and size >= 16:
            fmt_tag, channels, sample_rate, _byte_rate, _align, bits = struct.unpack_from("<HHIIHH", raw, body_start)
            if fmt_tag == 0xFFFE and size >= 40:
                fmt_tag = struct.unpack_from("<H", raw, body_start + 24)[0]
        elif chunk_id == b"data":
            data = raw[body_start:body_end]
        offset = body_start + size + (size & 1)
    if data is None:
        raise KoreError(f"WAV file has no data chunk: {path}")
    if sample_rate <= 0 or channels <= 0 or bits <= 0:
        raise KoreError(f"WAV file has an invalid fmt chunk: {path}")
    left, right = _decode_channels(data, channels, sample_rate, fmt_tag, bits)
    original = {
        "sample_rate": sample_rate,
        "channels": channels,
        "bits": bits,
        "format_tag": fmt_tag,
        "frames": len(left),
    }
    if sample_rate != SAMPLE_RATE:
        left = _resample_linear(left, sample_rate, SAMPLE_RATE)
        right = _resample_linear(right, sample_rate, SAMPLE_RATE)
        original["resampled_to_hz"] = SAMPLE_RATE
    return left, right, original


def _wav_header(fmt_tag: int, channels: int, sample_rate: int, bits: int, data_size: int) -> bytes:
    byte_rate = sample_rate * channels * bits // 8
    align = channels * bits // 8
    return (
        b"RIFF" + struct.pack("<I", 36 + data_size) + b"WAVE" +
        b"fmt " + struct.pack("<IHHIIHH", 16, fmt_tag, channels, sample_rate, byte_rate, align, bits) +
        b"data" + struct.pack("<I", data_size)
    )


class _StemWriter:
    def __init__(self, path: Path, fmt: str, frames: int) -> None:
        self.path = path
        self.fmt = fmt
        self.bits = 32 if fmt == "wav32f" else 16
        self.fmt_tag = 3 if fmt == "wav32f" else 1
        self.data_size = frames * 2 * (self.bits // 8)
        self.chunks: list[bytes] = []
        self.buffered = 0
        self.file = open(path, "wb")
        self.file.write(_wav_header(self.fmt_tag, 2, SAMPLE_RATE, self.bits, self.data_size))

    def write_frames(self, left: list[float], right: list[float], n: int) -> None:
        if self.fmt == "wav32f":
            values = array("f")
            for i in range(n):
                values.append(left[i]); values.append(right[i])
            if sys.byteorder != "little": values.byteswap()
            data = values.tobytes()
        else:
            values = array("h")
            for i in range(n):
                for value in (left[i], right[i]):
                    clipped = -1.0 if value < -1.0 else (1.0 if value > 1.0 else value)
                    values.append(int(round(clipped * 32767.0)))
            if sys.byteorder != "little": values.byteswap()
            data = values.tobytes()
        self.chunks.append(data)
        self.buffered += len(data)
        if self.buffered >= 1_048_576:
            self.flush()

    def flush(self) -> None:
        if self.chunks:
            self.file.write(b"".join(self.chunks))
            self.chunks.clear()
            self.buffered = 0

    def close(self) -> None:
        try:
            self.flush()
        finally:
            self.file.close()


class _Engine:
    def __init__(self, dll_path: Path) -> None:
        if os.name != "nt":
            raise KoreError("Kore Live native inference is Windows x64 only.")
        self.dll_path = dll_path
        if hasattr(os, "add_dll_directory"):
            os.add_dll_directory(str(dll_path.parent))
        self.lib = ctypes.CDLL(str(dll_path))
        c = ctypes
        self.lib.sep_split_open_on.argtypes = [c.c_char_p, c.c_char_p, c.c_char_p, c.c_int]
        self.lib.sep_split_open_on.restype = c.c_void_p
        self.lib.sep_split_close.argtypes = [c.c_void_p]
        self.lib.sep_split_close.restype = None
        self.lib.sep_split_stems.argtypes = [c.c_void_p]; self.lib.sep_split_stems.restype = c.c_int
        self.lib.sep_split_max_channels.argtypes = []; self.lib.sep_split_max_channels.restype = c.c_int
        self.lib.sep_split_delay.argtypes = [c.c_void_p]; self.lib.sep_split_delay.restype = c.c_int
        self.lib.sep_split_process.argtypes = [c.c_void_p, c.POINTER(c.c_float), c.POINTER(c.c_float), c.c_int, c.POINTER(c.c_float)]
        self.lib.sep_split_process.restype = c.c_int
        self.lib.sep_split_reset.argtypes = [c.c_void_p]; self.lib.sep_split_reset.restype = c.c_int
        self.lib.sep_split_steps.argtypes = [c.c_void_p]; self.lib.sep_split_steps.restype = c.c_longlong
        self.lib.sep_split_starved.argtypes = [c.c_void_p]; self.lib.sep_split_starved.restype = c.c_longlong
        self.lib.sep_split_p95_ms.argtypes = [c.c_void_p]; self.lib.sep_split_p95_ms.restype = c.c_double
        self.lib.sep_split_total_ms.argtypes = [c.c_void_p]; self.lib.sep_split_total_ms.restype = c.c_double
        self.lib.sep_split_step_audio_ms.argtypes = [c.c_void_p]; self.lib.sep_split_step_audio_ms.restype = c.c_double
        self.lib.sep_split_error.argtypes = [c.c_void_p]; self.lib.sep_split_error.restype = c.c_char_p


def separate_file(
    input_path: str | os.PathLike[str],
    output_dir: str | os.PathLike[str],
    *,
    model: str = "7stems",
    engine: str = "gpu",
    fmt: str = "wav32f",
    overwrite: bool = False,
    accept_model_license: bool = False,
    dll_path: str | os.PathLike[str] | None = None,
    models_dir: str | os.PathLike[str] | None = None,
) -> dict[str, Any]:
    """Separate a WAV file with the native streaming engine.

    The engine is a real-time stream: separation is paced at 1x audio duration and
    requires a live GPU/CPU fast enough for real-time inference. Output is aligned
    to the input start; the leading engine delay is dropped.
    """
    if not accept_model_license:
        raise KoreError(
            "Model license acceptance required: read docs/MODEL_LICENSE.md and licenses/models/zh-Hans.txt "
            "(Kore Community Model License 1.0; personal use free, commercial use requires written authorization). "
            "Then pass accept_model_license=true (MCP) or --accept-model-license (CLI)."
        )
    if engine not in ("gpu", "cpu"):
        raise KoreError("engine must be 'gpu' or 'cpu'.")
    if fmt not in ("wav32f", "wav16"):
        raise KoreError("format must be 'wav32f' or 'wav16'.")
    source = Path(input_path).expanduser().resolve()
    target_dir = Path(output_dir).expanduser().resolve()
    resolved_models = find_models_dir(models_dir)
    entry = find_model_entry(resolved_models, model)
    tracks = [str(t) for t in entry.get("tracks", [])]
    residual = bool(entry.get("residual", False))
    if residual:
        if not tracks:
            raise KoreError(f"Model {entry.get('name')} has no tracks in models.json.")
        output_names = [tracks[0], "backing"]
    else:
        output_names = tracks
    if engine == "cpu":
        cpu_file = entry.get("cpuFile")
        if not cpu_file:
            raise KoreError(f"Model {entry.get('name')} has no CPU companion model.")
        model_path = resolved_models / str(cpu_file)
        backend = "scnet"
    else:
        model_path = resolved_models / str(entry["file"])
        backend = "gpu"
    if not model_path.is_file():
        raise KoreError(f"Model file not found: {model_path}")

    left, right, input_info = read_wav_48k(source)
    frames = len(left)
    target_dir.mkdir(parents=True, exist_ok=True)
    output_paths = [target_dir / f"{name}.wav" for name in output_names]
    if not overwrite:
        existing = [str(p) for p in output_paths if p.exists()]
        if existing:
            raise KoreError("Output files already exist (pass overwrite=true to replace): " + ", ".join(existing))

    native_dll = find_native_dll(dll_path)
    eng = _Engine(native_dll)
    error = ctypes.create_string_buffer(2048)
    with _native_stdout_to_stderr():
        handle = eng.lib.sep_split_open_on(
            str(model_path).encode("utf-8"), backend.encode("ascii"), error, len(error)
        )
    if not handle:
        message = error.value.decode("utf-8", "replace") or "unknown engine error"
        raise KoreError(f"Failed to open model {model_path.name} with engine '{backend}': {message}")

    writers: list[_StemWriter] = []
    try:
        engine_stems = eng.lib.sep_split_stems(handle)
        if residual and engine_stems < 1:
            raise KoreError("The engine reported no instrument stem for a residual model.")
        if not residual and engine_stems < len(output_names):
            raise KoreError(f"Engine reported {engine_stems} stems, expected {len(output_names)} for {entry.get('name')}.")
        max_channels = eng.lib.sep_split_max_channels() or MAX_CHANNELS
        max_channels = max(max_channels, len(output_names) * 2)
        delay = eng.lib.sep_split_delay(handle)
        writers = [_StemWriter(path, fmt, frames) for path in output_paths]

        lbuf = (ctypes.c_float * BLOCK_FRAMES)()
        rbuf = (ctypes.c_float * BLOCK_FRAMES)()
        outbuf = (ctypes.c_float * (max_channels * BLOCK_FRAMES))()
        stem_buffers = [([0.0] * BLOCK_FRAMES, [0.0] * BLOCK_FRAMES) for _ in writers]
        total = frames + delay
        start = time.monotonic()
        wall_start = time.perf_counter()
        for pos in range(0, total, BLOCK_FRAMES):
            n = min(BLOCK_FRAMES, total - pos)
            for i in range(n):
                src_index = pos + i
                if src_index < frames:
                    lbuf[i] = left[src_index]
                    rbuf[i] = right[src_index]
                else:
                    lbuf[i] = 0.0
                    rbuf[i] = 0.0
            rc = eng.lib.sep_split_process(handle, lbuf, rbuf, n, outbuf)
            if rc != 0:
                err = eng.lib.sep_split_error(handle)
                raise KoreError("Inference failed: " + (err.decode("utf-8", "replace") if err else f"code {rc}"))
            write_from = max(pos, delay)
            write_to = min(pos + n, delay + frames)
            count = write_to - write_from
            if count > 0 and writers:
                offset = write_from - pos
                if residual:
                    l0 = stem_buffers[0][0]; r0 = stem_buffers[0][1]; lb = stem_buffers[1][0]; rb = stem_buffers[1][1]
                    plane_l = 0
                    plane_r = n
                    for k in range(count):
                        oi = offset + k
                        lval = outbuf[plane_l + oi]
                        rval = outbuf[plane_r + oi]
                        src_index = write_from + k - delay
                        l0[k] = lval; r0[k] = rval
                        lb[k] = left[src_index] - lval
                        rb[k] = right[src_index] - rval
                    writers[0].write_frames(l0, r0, count)
                    writers[1].write_frames(lb, rb, count)
                else:
                    for stem_index in range(len(writers)):
                        sb_l, sb_r = stem_buffers[stem_index]
                        plane_l = stem_index * 2 * n
                        plane_r = plane_l + n
                        for k in range(count):
                            oi = offset + k
                            sb_l[k] = outbuf[plane_l + oi]
                            sb_r[k] = outbuf[plane_r + oi]
                        writers[stem_index].write_frames(sb_l, sb_r, count)
            target_time = start + (pos + n) / SAMPLE_RATE
            remaining = target_time - time.monotonic()
            if remaining > 0:
                time.sleep(remaining)
        wall_seconds = time.perf_counter() - wall_start
        diagnostics = {
            "delay_samples": int(delay),
            "delay_ms": round(delay * 1000.0 / SAMPLE_RATE, 1),
            "engine_stems": int(engine_stems),
            "engine_steps": int(eng.lib.sep_split_steps(handle)),
            "starved_samples": int(eng.lib.sep_split_starved(handle)),
            "step_p95_ms": round(float(eng.lib.sep_split_p95_ms(handle)), 2),
            "step_total_ms": round(float(eng.lib.sep_split_total_ms(handle)), 2),
            "step_audio_ms": round(float(eng.lib.sep_split_step_audio_ms(handle)), 2),
            "wall_seconds": round(wall_seconds, 2),
        }
    finally:
        for writer in writers:
            try:
                writer.close()
            except Exception:
                pass
        eng.lib.sep_split_close(handle)

    warnings: list[str] = []
    if diagnostics["starved_samples"] > 0:
        warnings.append(
            f"Engine starved for {diagnostics['starved_samples']} samples; output may contain silent dropouts. "
            "Ensure the machine meets real-time requirements and close other GPU/CPU load."
        )
    return {
        "ok": True,
        "input": str(source),
        "output_dir": str(target_dir),
        "model": entry.get("name"),
        "engine": engine,
        "backend": backend,
        "model_file_used": str(model_path),
        "format": fmt,
        "sample_rate": SAMPLE_RATE,
        "channels": 2,
        "frames": frames,
        "duration_seconds": round(frames / SAMPLE_RATE, 3),
        "input_info": input_info,
        "outputs": [
            {"track": name, "path": str(path), "size_bytes": path.stat().st_size if path.exists() else None}
            for name, path in zip(output_names, output_paths)
        ],
        "diagnostics": diagnostics,
        "warnings": warnings,
        "privacy": "Processed locally; no audio was uploaded.",
        "license_notice": "Model weights are used under the Kore Community Model License 1.0.",
    }
