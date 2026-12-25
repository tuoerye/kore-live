# AGENTS.md

Guidance for coding agents and AI assistants working with the Kore Live repository.

## Project

Kore Live is a local, real-time audio source separation desktop app for Windows. It separates currently playing music into seven stems, or an Erhu/backing split, and lets the user remix with faders, mute and solo. Inference runs locally; audio is never uploaded.

- Canonical repository: https://github.com/tuoerye/kore-live
- Official website: https://www.korepocket.com/
- Contact: support@korepocket.com
- Product name: **Kore Live** (executable `Kore Live.exe`). `Separatit` is the legacy upstream name and remains in some paths/namespaces; do not rename user-facing strings back to it.
- Current release: `v1.0.1` (installer `KoreLive-Windows-x64-Setup-1.0.1.exe`).

## Read without downloading model weights

The repository intentionally tracks four `.gguf` weights (about 192 MB total). To inspect or change source code without fetching them, use a sparse clone:

```bash
git clone --depth 1 --filter=blob:none --sparse https://github.com/tuoerye/kore-live.git
cd kore-live
git sparse-checkout set windows engine docs licenses
```

Root files and the directories above remain available. For model metadata without weights, read `models/models.json`, `models/README.md` and `models/SHA256SUMS.txt` from the GitHub file view or raw URLs.

## Repository map

| Path | Contents |
| --- | --- |
| `windows/Separatit/` | WPF (.NET 8) desktop app; UI, audio, settings, license consent, localization in `Assets/Strings.json` and `Assets/License/` |
| `windows/native/` | Windows native bridge (`separatit_native.dll`); CMake project |
| `engine/` | Native streaming inference engine (ggml / SubRoformer / SCNet C ABI); entry point `engine/include/srf_stream.h` |
| `models/` | `models.json` manifest, four GGUF weights, checksums and model README |
| `tools/` | Headless CLI and zero-dependency stdio MCP server (`kore_core.py`, `kore_cli.py`, `kore_mcp.py`) |
| `docs/` | 11-language READMEs, `MODEL_LICENSE.md`, `THIRD_PARTY_NOTICES.md`, `mcp-server.md`, screenshots and logo |
| `licenses/models/` | Community Model License 1.0 texts (Chinese is authoritative); third-party notices under `windows/licenses/` |
| `windows/KoreLive.iss`, `windows/publish.ps1` | Inno Setup script and build/packaging entry point |

## Canonical product facts

Keep these facts identical across README, docs, `llms.txt`, release notes and UI copy:

- Platform: Windows 10 1809 (build 17763) or later / Windows 11, x64.
- Stack: WPF on .NET 8 plus local native inference (Vulkan GPU or CPU).
- Models:
  - `sprime7_350000_f16.gguf` — 7stems, seven stems (GPU / Vulkan).
  - `scnet7_500000.gguf` — hidden CPU companion for 7stems (SCNet seven-source).
  - `erhu_v350000_f16.gguf` — Erhu, instrument / backing (GPU / Vulkan).
  - `scnet_erhu_180000.gguf` — hidden CPU companion for Erhu (SCNet single-source).
- UI: 11 languages; dark/light theme and follow-system language are supported.
- First launch: opens the About page; the user must tick the consent checkbox for the Kore Community Model License 1.0 before entering the main window. Later launches open the main window. The license is always available in Settings.
- CPU minimum: recent x64 CPU with AVX2 and FMA, 8 cores / 16 threads class or higher (for example Intel Core i7-12700 / AMD Ryzen 7 5800X or newer). Memory: 8 GB minimum, 16 GB recommended.
- GPU fallback: when a GPU cannot keep its real-time deadline, the engine steps down automatically (80 ms tier -> 160 ms -> 240 ms) and finally switches to the CPU companion model (or reverts to original audio if CPU is also too slow); no manual tier switch is exposed.
- Offline privacy: no audio upload and no cloud separation service.
- Measured latency (Core Ultra 7 265K + RTX 4070 SUPER; see `docs/performance.md`): GPU output latency about 337 ms (per-step p95 about 36–49 ms, 80 ms step budget); CPU output latency about 1.47–1.54 s (per-step p95 about 0.41–0.47 s, 683 ms step budget). Report these as measured values on that hardware, not universal guarantees.
- Release assets: installer bundles the .NET runtime, a copy of the VB-CABLE driver installer (installed only when missing) and licensed model weights.

## Build and checks

See `windows/README.md` for full prerequisites (Visual Studio 2022+ C++ workload, CMake 3.21+, .NET 8 SDK, Vulkan SDK, Inno Setup 6).

```powershell
# Full app + native library + installer
.\windows\publish.ps1

# WPF app only, reusing a native DLL
dotnet build .\windows\Separatit\Separatit.csproj -c Release -p:SeparatitNativeDll="C:\Path\To\separatit_native.dll"
```

Python CLI/MCP helpers (no third-party dependencies):

```bat
python -m py_compile tools\kore_core.py tools\kore_cli.py tools\kore_mcp.py tools\discovery_metrics.py
python tools\kore_cli.py models
python tools\kore_cli.py model-info Erhu
```

On a non-Windows host the WPF app and installer cannot be built or verified. Do not claim a runtime/UI check succeeded unless it was actually run on Windows. Keep build artifacts (`bin/`, `obj/`, `build/`, `dist/`) out of commits.

## Editing rules

- **Never mix the licenses.** Source code is MIT (retain upstream copyright notices). Model weights and their derivatives are governed by the Kore Community Model License 1.0, are not MIT, and require written authorization for commercial use. Do not edit `docs/MODEL_LICENSE.md`, `licenses/models/*.txt`, or `windows/Separatit/Assets/License/*.txt` without explicit maintainer/legal approval.
- Do not remove or weaken license/consent language, third-party notices, or first-run consent behavior.
- If user-facing text changes, update all 11 locales in `windows/Separatit/Assets/Strings.json` where applicable, plus the matching README translations (`README.md` and `docs/README.*.md`) when the change affects public documentation.
- If models are added, renamed or replaced, update `models/models.json`, `models/README.md`, `models/SHA256SUMS.txt`, `llms.txt`, and the release checksums together.
- Do not add unrelated binaries or personal paths. `.gguf` files are intentionally tracked in this repository; do not migrate to Git LFS without maintainer approval.
- Keep `AGENTS.md`, `llms.txt`, `models/SHA256SUMS.txt` and release metadata in sync when facts, version, model set or download links change.
- Keep latency figures consistent across README translations, `docs/performance.md`, `docs/mcp-server.md` and `llms.txt`; re-measure before changing published numbers.
- Keep the CLI/MCP tool names, `docs/mcp-server.md`, `llms.txt` and the mandatory model-license acceptance gate (`accept_model_license`) in sync when separation behavior or license terms change.

## Release metadata

- Latest stable release: https://github.com/tuoerye/kore-live/releases/latest
- Direct installer: https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe
- Model checksums: `models/SHA256SUMS.txt` (also attached to Releases as `SHA256SUMS.txt`)
- After a release, update `llms.txt` and checksum links if filenames, version or hashes differ.
