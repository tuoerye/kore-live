# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**Ein Lied auseinandernehmen.** Kore Live ist eine Windows-Desktop-App für lokale Echtzeit-Musikquellentrennung: Sie zerlegt den laufenden Song in sieben Instrumentenspuren, die sich mit Fadern, Stummschaltung und Solo sofort neu abmischen lassen. Die gesamte Inferenz läuft auf Ihrem Rechner; Audio wird nie hochgeladen.

**[Windows-x64-Installer herunterladen](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Versionshinweise](https://github.com/tuoerye/kore-live/releases/latest) · [Offizielle Website](https://www.korepocket.com/)

| Plattform | Trennmodelle | Ausführung | Lizenz |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** (7 Spuren) · **Erhu** (Erhu / Begleitung) | Lokale Inferenz · Vulkan-GPU oder CPU · kein Audio-Upload | Code MIT · Modellgewichte unter Community-Modelllizenz 1.0 |

Gemessene Latenz (Core Ultra 7 265K + RTX 4070 SUPER): Die Ausgangslatenz im GPU-Modus liegt bei etwa 0,34 s (Schritt-p95 etwa 36–49 ms), im CPU-Modus bei etwa 1,47–1,54 s (Schritt-p95 etwa 0,41–0,47 s). Beide halten 1,0x Echtzeit; siehe [gemessene Leistung](performance.md).

Agenten-Leitfaden [AGENTS.md](../AGENTS.md) · Maschinenlesbare Zusammenfassung [llms.txt](../llms.txt) · Modellliste [models/models.json](../models/models.json) · Gewichte und Prüfsummen [models/README.md](../models/README.md) · Aus Quellcode bauen [windows/README.md](../windows/README.md) · Modelllizenz [MODEL_LICENSE.md](MODEL_LICENSE.md) · Lokale CLI / MCP [mcp-server.md](mcp-server.md)

> Der Quellcode steht unter MIT-Lizenz. Modellgewichte unterliegen der Kore Community Model License 1.0 (für Privatpersonen kostenlos, gewerbliche Nutzung nur mit Genehmigung). Siehe [MODEL_LICENSE.md](MODEL_LICENSE.md).

## Screenshots

Die Oberfläche im hellen Design. Design und Oberflächensprache lassen sich in der App umstellen oder dem System folgen.

| 7stems · Vereinfachtes Chinesisch | 7stems · English | Erhu · Vereinfachtes Chinesisch | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="7stems-Hauptfenster (Vereinfachtes Chinesisch)"> | <img src="screenshots/7stems-en.png" width="210" alt="7stems-Hauptfenster (English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Erhu-Hauptfenster (Vereinfachtes Chinesisch)"> | <img src="screenshots/erhu-en.png" width="210" alt="Erhu-Hauptfenster (English)"> |

<details>
<summary>Erweitertes 7stems-Raumklang-Panel anzeigen (Vereinfachtes Chinesisch / English)</summary>

| Vereinfachtes Chinesisch | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="7stems-Raumklang (Vereinfachtes Chinesisch)"> | <img src="screenshots/spatial-en.png" width="360" alt="7stems-Raumklang (English)"> |

</details>

## Aktuelle Version

- Windows x64 (Windows 10 1809 oder neuer / Windows 11), WPF (.NET 8) + lokale native Inferenz-Engine (GPU über Vulkan / CPU).
- Verfügbare Modelle: **7stems** (Gesang, Bass, Schlagzeug, sonstige Instrumente, E-Gitarre, Akustikgitarre, Klavier) und **Erhu** (Erhu / Begleitung).
- Der GPU-Modus nutzt die Modelle 7stems und Erhu. Der CPU-Modus nutzt die leichten begleitenden SCNet-Modelle für 7stems und Erhu; die Klangqualität ist etwas geringer und die Geschwindigkeit niedriger, daher empfiehlt die Einstellungsseite die GPU.
- Reicht die GPU-Leistung nicht aus, senkt die Engine die Last automatisch stufenweise; genügt selbst die leichteste Stufe nicht, wechselt sie ohne manuelle Einstellung auf das CPU-Begleitmodell.
- Oberfläche in 11 Sprachen, helles/dunkles Design (systemabhängig) und systemsprachige Oberfläche; beim ersten Start wird die Info-Seite geöffnet und Sie müssen das Kästchen zur Zustimmung zur Community-Modelllizenz ankreuzen, bevor das Hauptfenster geöffnet wird; die Modelllizenz ist in den Einstellungen einsehbar; Hinweise auf offizielle Website und mobile Apps am Ende der Einstellungen.
- Dieses Repository enthält den **Quellcode** und die Modellgewichte unter `models/`; der offizielle Installer mit den enthaltenen Gewichten ist unter **Releases** verfügbar.

## Systemanforderungen

- Windows 10 1809 (Build 17763) oder neuer / Windows 11, x64.
- Erfordert einen x64-Prozessor mit AVX2- und FMA-Unterstützung.
- GPU-Modus: diskrete Vulkan-fähige Grafikkarte mit aktuellem Herstellertreiber; die hochwertigen Modelle 7stems und Erhu laufen im GPU-Modus.
- Mindestens für den CPU-Modus: ein neuerer x64-Prozessor der Klasse 8 Kerne / 16 Threads oder höher (Intel Core i7-12700 / AMD Ryzen 7 5800X oder besser; Notebooks: Intel Core i7-12700H / AMD Ryzen 7 6800H oder besser). Ältere Dual-Core-, Quad-Core- oder stromsparende Notebooks erfüllen die Echtzeitanforderungen des CPU-Modus nicht; verwenden Sie stattdessen ein Gerät mit diskreter Vulkan-fähiger GPU.
- Arbeitsspeicher: mindestens 8 GB, 16 GB empfohlen; die tatsächliche Nutzbarkeit hängt von GPU/Treiber und dem gewählten Modell ab.

## Download und Verwendung

Laden Sie `KoreLive-Windows-x64-Setup-1.0.1.exe` von GitHub Releases herunter. Der Installer enthält die Laufzeitumgebung, eine Kopie des VB-CABLE-Treiberinstallers (wird nur installiert, wenn dieser virtuelle Audiotreiber fehlt) sowie lizenzierte Modellgewichte. Beim ersten Start lesen Sie die Community-Modelllizenz auf der Info-Seite und kreuzen zur Zustimmung das Kästchen an, um fortzufahren. Weitere mobile Instrumententrennung (Gesang, Gitarre, Bass, Schlagzeug, Klavier, Dizi, Erhu, Guzheng, Guqin, Pipa, Hulusi, Suona, Xiao, Yangqin, Saxofon, Akkordeon, Klarinette, Handpan, Mundharmonika, Harfe, Trompete, Flöte) finden Sie auf unserer offiziellen Website.

Offizielle Website: <https://www.korepocket.com/> · Kontakt: <support@korepocket.com>

## Aus dem Quellcode bauen

Stellen Sie vor dem Bau sicher, dass die `.gguf`-Dateien in `models/` enthalten sind (Dateinamen, Größen und SHA-256 in [models/README.md](../models/README.md)). Build-Umgebung und Schritte: [windows/README.md](../windows/README.md).

```powershell
.\windows\publish.ps1
```

Erfordert Visual Studio 2022+ (Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK und Inno Setup 6. Das Build-Skript lädt VB-CABLE, Eigen, OpenBLAS und weitere Abhängigkeiten von offiziellen Quellen herunter und prüft sie; der Build verwendet die im Repository enthaltenen Modelldateien.

## Lizenz und Grenzen

| Komponente | Lizenz | Hinweise |
| --- | --- | --- |
| Anwendungsquellcode, Engine-Anpassungen, Build-Skripte | [MIT](../LICENSE) | Freie Nutzung, Änderung, Weitergabe und kommerzielle Nutzung |
| In der vorkompilierten Installation enthaltene Drittanbieter-Komponenten | Jeweilige Lizenzen | Siehe [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) und `../windows/licenses/` |
| Modellgewichte von Kore Live 7stems / Erhu / SCNet | Kore Community Model License 1.0 | **Keine Open-Source-Lizenz**; maßgeblich ist die chinesische Fassung. Für Privatpersonen kostenlos (einschließlich Plattformwerbung, Trinkgelder, Mitgliedschaften und Einnahmenbeteiligung); Organisationen und kommerzielle Nutzung benötigen eine schriftliche Genehmigung; Weitergabe der Gewichte, Online-Trenndienste und Training konkurrierender Modelle sind untersagt. Volltext in `../licenses/models/zh-Hans.txt` und 10 weiteren Übersetzungen |

Modelllizenz und Codelizenz sind unabhängig; prüfen Sie vor einer kommerziellen Nutzung, ob beide Ihren Anwendungsfall abdecken.

## Danksagung

- [Separatit](https://github.com/open-string/Separatit) (© 2026 Yihui Xiong, MIT) sowie die vorgelagerten Projekte [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) und weitere Open-Source-Arbeiten.
- VB-CABLE von [VB-Audio](https://vb-audio.com/).
- Alle Modelle wurden von diesem Projekt selbst trainiert/angepasst; die Gewichte werden mit dem Repository unter der Kore Community Model License 1.0 verteilt.
