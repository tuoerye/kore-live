# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**노래를 트랙으로 나눠 듣기.** Kore Live는 Windows용 로컬 실시간 음원 분리 데스크톱 앱입니다. 재생 중인 곡을 7개 악기 트랙으로 분리하고 페이더, 음소거, 솔로로 즉시 리믹스할 수 있습니다. 모든 추론은 로컬에서 실행되며 오디오를 업로드하지 않습니다.

**[Windows x64 설치 프로그램 다운로드](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [릴리스 노트](https://github.com/tuoerye/kore-live/releases/latest) · [공식 웹사이트](https://www.korepocket.com/)

| 플랫폼 | 분리 모델 | 실행 방식 | 라이선스 |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems**(7트랙) · **Erhu**(얼후 / 반주) | 기기 내 추론 · Vulkan GPU 또는 CPU · 오디오 업로드 없음 | 코드 MIT · 모델 가중치 커뮤니티 모델 라이선스 1.0 |

실측 지연 시간(Core Ultra 7 265K + RTX 4070 SUPER): GPU 모드 출력 지연은 약 0.34초(단계별 p95 약 36–49ms), CPU 모드는 약 1.47–1.54초(단계별 p95 약 0.41–0.47초)입니다. 두 모드 모두 1.0x 실시간을 유지합니다. 자세한 내용은 [실측 성능](performance.md)을 참고하세요.

에이전트 가이드 [AGENTS.md](../AGENTS.md) · 기계 판독 요약 [llms.txt](../llms.txt) · 모델 목록 [models/models.json](../models/models.json) · 가중치 및 체크섬 [models/README.md](../models/README.md) · 소스에서 빌드 [windows/README.md](../windows/README.md) · 모델 라이선스 [MODEL_LICENSE.md](MODEL_LICENSE.md) · 로컬 CLI / MCP [mcp-server.md](mcp-server.md)

> 소스 코드는 MIT 라이선스입니다. 모델 가중치에는 「Kore 커뮤니티 모델 라이선스 1.0」(개인 무료, 상업적 사용은 허가 필요)이 적용됩니다. 자세한 내용은 [MODEL_LICENSE.md](MODEL_LICENSE.md)를 참고하세요.

## 화면 미리보기

라이트 테마 화면입니다. 테마와 인터페이스 언어는 앱에서 변경하거나 시스템 설정을 따르도록 설정할 수 있습니다.

| 7stems · 중국어 간체 | 7stems · English | Erhu · 중국어 간체 | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="7stems 메인 화면(중국어 간체)"> | <img src="screenshots/7stems-en.png" width="210" alt="7stems 메인 화면(English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Erhu 메인 화면(중국어 간체)"> | <img src="screenshots/erhu-en.png" width="210" alt="Erhu 메인 화면(English)"> |

<details>
<summary>7stems 공간 오디오 패널 펼쳐 보기(중국어 간체 / English)</summary>

| 중국어 간체 | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="7stems 공간 오디오(중국어 간체)"> | <img src="screenshots/spatial-en.png" width="360" alt="7stems 공간 오디오(English)"> |

</details>

## 현재 버전

- Windows x64(Windows 10 1809 이상 / Windows 11), WPF(.NET 8) + 로컬 네이티브 추론 엔진(Vulkan GPU / CPU).
- 사용 가능한 모델: **7stems**(보컬, 베이스, 드럼, 기타 악기, 일렉트릭 기타, 어쿠스틱 기타, 피아노의 7트랙) 및 **Erhu**(얼후 / 반주).
- GPU 모드에서는 7stems와 Erhu 모델을 실행합니다. CPU 모드에서는 7stems와 Erhu용 경량 SCNet 동반 모델을 실행하며, 음질이 약간 낮고 속도가 느려 설정 화면에서 GPU 사용을 권장합니다.
- GPU 성능이 부족하면 자동으로 단계별로 부하를 낮추고, 가장 가벼운 단계로도 부족하면 CPU 동반 모델로 자동 전환합니다(설정 조작 불필요).
- 11개 언어 UI, 다크/라이트 테마(시스템 연동), 시스템 언어 따르기 지원. 첫 실행 시 정보 페이지가 열리며, 커뮤니티 모델 라이선스에 동의하는 체크박스를 선택해야 메인 화면으로 들어갈 수 있고, 설정 화면에서 라이선스를 열람할 수 있으며, 공식 웹사이트와 모바일 앱 안내가 설정 화면 하단에 있습니다.
- 이 저장소에는 **소스 코드**와 `models/` 아래의 모델 가중치가 포함되어 있습니다. 모델 가중치가 내장된 공식 설치 프로그램은 이 저장소의 **Releases**에 게시되어 있습니다.

## 시스템 요구 사항

- Windows 10 1809(build 17763) 이상 / Windows 11, x64.
- AVX2 및 FMA를 지원하는 x64 프로세서가 필요합니다.
- GPU 모드: Vulkan을 지원하는 외장 그래픽 카드와 최신 제조사 드라이버가 필요합니다. 고품질 7stems 및 Erhu 모델은 GPU 모드에서 실행됩니다.
- CPU 모드 최소 사양: 최신 8코어 16스레드급 이상의 x64 프로세서(Intel Core i7-12700 / AMD Ryzen 7 5800X 이상, 노트북은 Intel Core i7-12700H / AMD Ryzen 7 6800H 이상). 구형 듀얼 코어·쿼드 코어 또는 저전력 노트북은 CPU 모드의 실시간 요구 사항을 충족하지 못하므로 Vulkan 지원 외장 GPU가 있는 장치를 사용하세요.
- 메모리: 최소 8GB, 16GB 권장. 실제 사용 가능 여부는 GPU/드라이버와 선택한 모델에 따라 다릅니다.

## 다운로드 및 사용

GitHub Releases에서 `KoreLive-Windows-x64-Setup-1.0.1.exe`를 다운로드하세요. 설치 프로그램에는 런타임, VB-CABLE 드라이버 설치 사본(해당 가상 오디오 드라이버가 없을 때만 설치), 라이선스가 허여된 모델 가중치가 포함됩니다. 첫 실행 시 정보 페이지에서 커뮤니티 모델 라이선스를 읽고 동의란을 선택해야 계속할 수 있습니다. 더 많은 모바일 악기 분리(보컬, 기타, 베이스, 드럼, 피아노, 디즈, 얼후, 구정, 구친, 비파, 후루스, 수오나, 샤오, 양친, 색소폰, 아코디언, 클라리넷, 핸드팬, 하모니카, 하프, 트럼펫, 플루트)는 공식 웹사이트에서 이용할 수 있습니다.

공식 웹사이트: <https://www.korepocket.com/> · 문의: <support@korepocket.com>

## 소스에서 빌드

빌드 전에 `models/`에 저장소에 포함된 `.gguf` 파일이 있는지 확인하세요(파일 이름, 크기, SHA-256은 [models/README.md](../models/README.md) 참고). 빌드 환경과 절차는 [windows/README.md](../windows/README.md)를 참고하세요.

```powershell
.\windows\publish.ps1
```

Visual Studio 2022 이상(Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK, Inno Setup 6가 필요합니다. 빌드 스크립트는 VB-CABLE, Eigen, OpenBLAS 등 종속 항목을 공식 배포처에서 다운로드해 검증합니다. 빌드에는 저장소에 포함된 모델 파일을 그대로 사용합니다.

## 라이선스와 범위

| 항목 | 라이선스 | 설명 |
| --- | --- | --- |
| 애플리케이션 소스 코드, 엔진 적응 코드, 빌드 스크립트 | [MIT](../LICENSE) | 자유로운 사용, 수정, 재배포, 상업적 이용 가능 |
| 사전 빌드된 설치 프로그램에 포함된 제3자 구성 요소 | 각자의 라이선스 | [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 및 `../windows/licenses/` 참고 |
| Kore Live 7stems / Erhu / SCNet 등 모델 가중치 | Kore 커뮤니티 모델 라이선스 1.0 | **오픈소스 라이선스가 아닙니다**. 중국어 원문이 우선합니다. 개인은 무료(플랫폼 광고, 후원, 멤버십, 수익 배분 포함), 법인 및 상업적 사용은 서면 허가가 필요합니다. 가중치 재배포, 온라인 분리 서비스, 경쟁 모델 학습은 금지됩니다. 전문은 `../licenses/models/zh-Hans.txt` 및 기타 10개 언어 번역 참고 |

모델 라이선스와 코드 라이선스는 서로 독립적입니다. 상업용 제품이나 서비스에 사용하기 전에 두 라이선스가 각각 해당 용도를 포함하는지 확인하세요.

## 감사의 말

- [Separatit](https://github.com/open-string/Separatit)(© 2026 Yihui Xiong, MIT) 및 업스트림 [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) 등의 오픈소스 작업.
- [VB-Audio](https://vb-audio.com/)의 VB-CABLE.
- 모든 모델은 이 프로젝트가 직접 학습/적응한 것이며, 가중치는 저장소에 포함되어 「Kore 커뮤니티 모델 라이선스 1.0」에 따라 제공됩니다.
