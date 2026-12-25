# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**Separa una canción para escucharla por partes.** Kore Live es una aplicación de escritorio para Windows de separación de fuentes musicales local y en tiempo real: divide la canción que se está reproduciendo en siete pistas de instrumentos y permite remezclarlas al instante con faders, silencio y solo. Toda la inferencia se ejecuta en tu equipo; el audio nunca se sube a la nube.

**[Descargar instalador para Windows x64](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Notas de versión](https://github.com/tuoerye/kore-live/releases/latest) · [Sitio oficial](https://www.korepocket.com/)

| Plataforma | Modelos de separación | Ejecución | Licencia |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** (7 pistas) · **Erhu** (erhu / acompañamiento) | Inferencia local · GPU Vulkan o CPU · el audio no se sube | Código MIT · pesos bajo Licencia de Modelos Comunitarios 1.0 |

Latencia medida (Core Ultra 7 265K + RTX 4070 SUPER): la latencia de salida en modo GPU es de unos 0.34 s (p95 por paso de unos 36–49 ms); en modo CPU es de unos 1.47–1.54 s (p95 por paso de unos 0.41–0.47 s). Ambos mantienen 1.0x en tiempo real; consulta [rendimiento medido](performance.md).

Guía para agentes [AGENTS.md](../AGENTS.md) · Resumen legible por máquina [llms.txt](../llms.txt) · Lista de modelos [models/models.json](../models/models.json) · Pesos y sumas de verificación [models/README.md](../models/README.md) · Compilar desde el código [windows/README.md](../windows/README.md) · Licencia de modelos [MODEL_LICENSE.md](MODEL_LICENSE.md) · CLI / MCP local [mcp-server.md](mcp-server.md)

> El código fuente tiene licencia MIT. Los pesos de los modelos se rigen por la Licencia de Modelos Comunitarios de Kore 1.0 (gratis para uso personal; el uso comercial requiere autorización). Consulta [MODEL_LICENSE.md](MODEL_LICENSE.md).

## Capturas de pantalla

Interfaz en tema claro. El tema y el idioma de la interfaz se pueden cambiar en la aplicación o seguir al sistema.

| 7stems · Chino simplificado | 7stems · English | Erhu · Chino simplificado | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="Ventana principal de 7stems (chino simplificado)"> | <img src="screenshots/7stems-en.png" width="210" alt="Ventana principal de 7stems (English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Ventana principal de Erhu (chino simplificado)"> | <img src="screenshots/erhu-en.png" width="210" alt="Ventana principal de Erhu (English)"> |

<details>
<summary>Mostrar el panel de audio espacial de 7stems expandido (chino simplificado / English)</summary>

| Chino simplificado | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="Audio espacial de 7stems (chino simplificado)"> | <img src="screenshots/spatial-en.png" width="360" alt="Audio espacial de 7stems (English)"> |

</details>

## Versión actual

- Windows x64 (Windows 10 1809 o posterior / Windows 11), WPF (.NET 8) + motor de inferencia nativo local (GPU mediante Vulkan / CPU).
- Modelos disponibles: **7stems** (voz, bajo, batería, otros instrumentos, guitarra eléctrica, guitarra acústica y piano) y **Erhu** (erhu / acompañamiento).
- El modo GPU ejecuta los modelos 7stems y Erhu. El modo CPU ejecuta los modelos complementarios ligeros SCNet para 7stems y Erhu; la calidad es algo menor y la velocidad más lenta, y la configuración recomienda usar GPU.
- Si la GPU no da abasto, el motor reduce la carga automáticamente por niveles; si ni el nivel más ligero alcanza, cambia al modelo complementario de CPU sin tocar la configuración.
- Interfaz en 11 idiomas, tema claro/oscuro (según el sistema) e idioma que sigue al sistema; la página Acerca de se abre en el primer inicio y debes marcar la casilla para aceptar la licencia comunitaria del modelo antes de entrar en la ventana principal; el visor de licencias está en Ajustes; los enlaces al sitio oficial y a las apps móviles están al final de Ajustes.
- Este repositorio incluye el **código fuente** y los pesos de los modelos en `models/`; el instalador oficial con los pesos incluidos está disponible en **Releases**.

## Requisitos del sistema

- Windows 10 1809 (build 17763) o posterior / Windows 11, x64.
- Requiere un procesador x64 compatible con AVX2 y FMA.
- Modo GPU: tarjeta gráfica dedicada compatible con Vulkan y controladores actualizados; los modelos 7stems y Erhu de alta calidad se ejecutan en modo GPU.
- Mínimo para modo CPU: un procesador x64 reciente de 8 núcleos y 16 hilos o equivalente (Intel Core i7-12700 / AMD Ryzen 7 5800X o superior; portátiles: Intel Core i7-12700H / AMD Ryzen 7 6800H o superior). Los portátiles antiguos de doble núcleo, cuatro núcleos o bajo consumo no cumplen los requisitos en tiempo real del modo CPU; utiliza un equipo con GPU dedicada compatible con Vulkan.
- Memoria: 8 GB mínimo, 16 GB recomendados; el rendimiento real depende de la GPU/controlador y del modelo seleccionado.

## Descarga y uso

Descarga `KoreLive-Windows-x64-Setup-1.0.1.exe` desde GitHub Releases. El instalador incluye el entorno de ejecución, una copia del instalador del controlador VB-CABLE (solo se instala si falta ese controlador de audio virtual) y los pesos de los modelos con licencia. En el primer inicio, lee y marca la casilla para aceptar la licencia comunitaria del modelo en la página Acerca de y continuar. Hay más separación de instrumentos para móvil (voz, guitarra, bajo, batería, piano, dizi, erhu, guzheng, guqin, pipa, hulusi, suona, xiao, yangqin, saxofón, acordeón, clarinete, handpan, armónica, arpa, trompeta, flauta); visita nuestro sitio web oficial.

Sitio oficial: <https://www.korepocket.com/> · Contacto: <support@korepocket.com>

## Compilar desde el código fuente

Antes de compilar, comprueba que los pesos `.gguf` están incluidos en `models/` (nombres, tamaños y SHA-256 en [models/README.md](../models/README.md)). Entorno y pasos de compilación: [windows/README.md](../windows/README.md).

```powershell
.\windows\publish.ps1
```

Requiere Visual Studio 2022+ (Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK e Inno Setup 6. El script descarga y verifica VB-CABLE, Eigen, OpenBLAS y otras dependencias desde sus fuentes oficiales; la compilación usa los archivos de modelo incluidos en el repositorio.

## Licencia y límites

| Elemento | Licencia | Notas |
| --- | --- | --- |
| Código fuente de la aplicación, adaptación del motor y scripts de compilación | [MIT](../LICENSE) | Uso, modificación, redistribución y uso comercial libres |
| Componentes de terceros incluidos en el instalador compilado | Sus propias licencias | Consulta [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) y `../windows/licenses/` |
| Pesos de modelos Kore Live 7stems / Erhu / SCNet | Licencia de Modelos Comunitarios de Kore 1.0 | **No es una licencia de código abierto**; prevalece la versión en chino. Gratis para personas (incluidos anuncios en plataformas, propinas, membresías y reparto de ingresos); organismos y uso comercial requieren autorización por escrito; prohibida la redistribución de pesos, los servicios de separación en línea y entrenar modelos competidores. Texto completo en `../licenses/models/zh-Hans.txt` y otras 10 traducciones |

La licencia de los modelos y la del código son independientes; antes de usar este proyecto en un producto o servicio comercial, comprueba que ambas cubren tu uso.

## Agradecimientos

- [Separatit](https://github.com/open-string/Separatit) (© 2026 Yihui Xiong, MIT) y sus proyectos predecesores [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) y otros trabajos de código abierto.
- VB-CABLE de [VB-Audio](https://vb-audio.com/).
- Todos los modelos fueron entrenados/adaptados por este proyecto; los pesos se distribuyen con el repositorio conforme a la Licencia de Modelos Comunitarios de Kore 1.0.
