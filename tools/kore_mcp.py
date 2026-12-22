#!/usr/bin/env python3
"""Zero-dependency MCP stdio server for Kore Live.

Implements the MCP JSON-RPC methods initialize, tools/list and tools/call.
Run it directly (``python tools/kore_mcp.py``) or configure it as a stdio MCP
server. Only stdout is used for JSON-RPC; diagnostics go to stderr.
"""

from __future__ import annotations

import json
import os
import sys
import traceback
from typing import Any

import kore_core

SERVER_NAME = "kore-live-mcp"
SERVER_VERSION = kore_core.VERSION
SUPPORTED_PROTOCOL_VERSIONS = ("2025-06-18", "2025-03-26", "2024-11-05")

TOOLS = [
    {
        "name": "list_models",
        "description": (
            "List Kore Live separation models (7stems and Erhu), their track names, "
            "GPU/CPU availability and model weights present on this machine."
        ),
        "inputSchema": {"type": "object", "properties": {}, "additionalProperties": False},
        "annotations": {"readOnlyHint": True},
    },
    {
        "name": "get_model_info",
        "description": (
            "Get details for one model: tracks, residual behavior, GPU and CPU companion files, "
            "availability, file sizes, SHA-256 checksums and output track names."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "model": {
                    "type": "string",
                    "description": "Model name or GGUF filename, e.g. '7stems' or 'Erhu'.",
                }
            },
            "required": ["model"],
            "additionalProperties": False,
        },
        "annotations": {"readOnlyHint": True},
    },
    {
        "name": "get_license_info",
        "description": (
            "Return the Kore Live license summary: code is MIT; model weights use the "
            "Kore Community Model License 1.0 (free personal use, commercial use requires "
            "written authorization, weights must not be redistributed separately)."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "language": {
                    "type": "string",
                    "enum": kore_core.LICENSE_LANGUAGES,
                    "description": "Language of the model license text (default: zh-Hans, authoritative).",
                },
                "include_full_text": {
                    "type": "boolean",
                    "description": "Include the full license text in the response (default: false).",
                },
            },
            "additionalProperties": False,
        },
        "annotations": {"readOnlyHint": True},
    },
    {
        "name": "separate_file",
        "description": (
            "Separate a local WAV file into stem WAV files with Kore Live's native engine. "
            "Runs entirely offline (no upload). The streaming engine processes at real-time "
            "pace, so a 3-minute track takes about 3 minutes plus model load time; clients "
            "should use a generous timeout. Returns output paths, duration and diagnostics. "
            "7stems writes 7 stems; Erhu writes instrument.wav and a residual backing.wav. "
            "Model weights are used under the Kore Community Model License 1.0. "
            "Measured output latency on Core Ultra 7 265K + RTX 4070 SUPER: GPU ~337 ms (step p95 36–49 ms), CPU ~1.47–1.54 s (step p95 0.41–0.47 s)."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "input_path": {"type": "string", "description": "Absolute path to a mono/stereo WAV file."},
                "output_dir": {"type": "string", "description": "Directory for output stem WAV files."},
                "model": {"type": "string", "default": "7stems", "description": "Model name or filename (default: 7stems)."},
                "engine": {"type": "string", "enum": ["gpu", "cpu"], "default": "gpu", "description": "gpu (Vulkan) or cpu (SCNet companion)."},
                "format": {"type": "string", "enum": ["wav32f", "wav16"], "default": "wav32f", "description": "Output WAV format."},
                "overwrite": {"type": "boolean", "default": False, "description": "Overwrite existing output files."},
                "accept_model_license": {
                    "type": "boolean",
                    "description": "Must be true. Confirms the user has read and agreed to the Kore Community Model License 1.0 (docs/MODEL_LICENSE.md; personal use free, commercial use requires written authorization).",
                },
            },
            "required": ["input_path", "output_dir", "accept_model_license"],
            "additionalProperties": False,
        },
    },
]


def _log(message: str) -> None:
    print(message, file=sys.stderr, flush=True)


def _call_tool(name: str, arguments: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(arguments, dict):
        raise kore_core.KoreError("Tool arguments must be an object.")
    if name == "list_models":
        return kore_core.list_models(kore_core.find_models_dir())
    if name == "get_model_info":
        model = arguments.get("model")
        if not isinstance(model, str) or not model.strip():
            raise kore_core.KoreError("Argument 'model' is required.")
        return kore_core.get_model_info(kore_core.find_models_dir(), model)
    if name == "get_license_info":
        language = arguments.get("language", "zh-Hans")
        include = bool(arguments.get("include_full_text", False))
        return kore_core.get_license_info(str(language), include_full_text=include)
    if name == "separate_file":
        input_path = arguments.get("input_path")
        output_dir = arguments.get("output_dir")
        if not isinstance(input_path, str) or not input_path.strip():
            raise kore_core.KoreError("Argument 'input_path' is required.")
        if not isinstance(output_dir, str) or not output_dir.strip():
            raise kore_core.KoreError("Argument 'output_dir' is required.")
        return kore_core.separate_file(
            input_path,
            output_dir,
            model=str(arguments.get("model", "7stems")),
            engine=str(arguments.get("engine", "gpu")),
            fmt=str(arguments.get("format", "wav32f")),
            overwrite=bool(arguments.get("overwrite", False)),
            accept_model_license=bool(arguments.get("accept_model_license", False)),
        )
    raise kore_core.KoreError(f"Unknown tool: {name}")


def _handle(request: dict[str, Any]) -> dict[str, Any] | None:
    method = request.get("method")
    request_id = request.get("id")
    params = request.get("params") or {}
    if not isinstance(params, dict):
        params = {}

    # Notifications have no id and must not get a response.
    is_notification = "id" not in request
    if method == "notifications/initialized" or method == "notifications/cancelled":
        return None
    if is_notification and method and method.startswith("notifications/"):
        return None

    def ok(result: dict[str, Any]) -> dict[str, Any]:
        return {"jsonrpc": "2.0", "id": request_id, "result": result}

    def err(code: int, message: str) -> dict[str, Any]:
        return {"jsonrpc": "2.0", "id": request_id, "error": {"code": code, "message": message}}

    if method == "initialize":
        requested = params.get("protocolVersion")
        version = requested if requested in SUPPORTED_PROTOCOL_VERSIONS else "2024-11-05"
        return ok({
            "protocolVersion": version,
            "capabilities": {"tools": {"listChanged": False}},
            "serverInfo": {"name": SERVER_NAME, "version": SERVER_VERSION},
            "instructions": (
                "Local, offline audio stem separation for Windows. Use list_models to see available models, "
                "get_model_info for tracks/checksums, get_license_info for license boundaries, and separate_file "
                "to process a local WAV into stem WAVs. Audio never leaves this machine."
            ),
        })
    if method == "ping":
        return ok({})
    if method == "tools/list":
        return ok({"tools": TOOLS})
    if method == "resources/list":
        return ok({"resources": []})
    if method == "prompts/list":
        return ok({"prompts": []})
    if method == "tools/call":
        name = params.get("name")
        if not isinstance(name, str):
            return err(-32602, "Missing tool name.")
        try:
            data = _call_tool(name, params.get("arguments") or {})
            text = json.dumps(data, ensure_ascii=False)
            return ok({"content": [{"type": "text", "text": text}], "isError": False})
        except kore_core.KoreError as exc:
            return ok({
                "content": [{"type": "text", "text": json.dumps({"ok": False, "error": str(exc)}, ensure_ascii=False)}],
                "isError": True,
            })
        except Exception as exc:  # unexpected: log traceback to stderr, return tool error
            _log(traceback.format_exc())
            return ok({
                "content": [{"type": "text", "text": json.dumps({"ok": False, "error": f"Unexpected error: {exc}"}, ensure_ascii=False)}],
                "isError": True,
            })
    return err(-32601, f"Method not found: {method}")


def main() -> int:
    # Keep fd 1 exclusively for JSON-RPC. Native engine libraries may print to stdout;
    # duplicate the protocol channel first, then send fd 1 to stderr.
    proto_fd = os.dup(1)
    os.dup2(2, 1)
    protocol = os.fdopen(proto_fd, "wb", buffering=0)
    _log(f"{SERVER_NAME} {SERVER_VERSION} ready (stdio)")
    for raw in sys.stdin.buffer:
        line = raw.decode("utf-8-sig", "replace").strip()
        if not line:
            continue
        try:
            request = json.loads(line)
        except json.JSONDecodeError as exc:
            response = {"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": f"Parse error: {exc}"}}
        else:
            if not isinstance(request, dict):
                response = {"jsonrpc": "2.0", "id": None, "error": {"code": -32600, "message": "Invalid Request"}}
            else:
                response = _handle(request)
        if response is not None:
            protocol.write((json.dumps(response, ensure_ascii=False) + "\n").encode("utf-8"))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
