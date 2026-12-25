# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**Separe a música para ouvir por partes.** Kore Live é um aplicativo de desktop para Windows de separação de fontes musicais local e em tempo real: divide a música em reprodução em sete faixas de instrumentos e permite remixá-las na hora com faders, mudo e solo. Toda a inferência roda na sua máquina; o áudio nunca é enviado para a nuvem.

**[Baixar instalador para Windows x64](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Notas da versão](https://github.com/tuoerye/kore-live/releases/latest) · [Site oficial](https://www.korepocket.com/)

| Plataforma | Modelos de separação | Execução | Licença |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** (7 faixas) · **Erhu** (erhu / acompanhamento) | Inferência local · GPU Vulkan ou CPU · áudio nunca é enviado | Código MIT · pesos sob Licença de Modelos Comunitários 1.0 |

Latência medida (Core Ultra 7 265K + RTX 4070 SUPER): a latência de saída no modo GPU é de cerca de 0,34 s (p95 por etapa de cerca de 36–49 ms); no modo CPU, cerca de 1,47–1,54 s (p95 por etapa de cerca de 0,41–0,47 s). Ambos mantêm 1,0x em tempo real; veja [desempenho medido](performance.md).

Guia para agentes [AGENTS.md](../AGENTS.md) · Resumo legível por máquina [llms.txt](../llms.txt) · Lista de modelos [models/models.json](../models/models.json) · Pesos e checksums [models/README.md](../models/README.md) · Compilar do código-fonte [windows/README.md](../windows/README.md) · Licença dos modelos [MODEL_LICENSE.md](MODEL_LICENSE.md) · CLI / MCP local [mcp-server.md](mcp-server.md)

> O código-fonte usa a licença MIT. Os pesos dos modelos seguem a Licença de Modelos Comunitários Kore 1.0 (gratuita para uso pessoal; uso comercial exige autorização). Veja [MODEL_LICENSE.md](MODEL_LICENSE.md).

## Capturas de tela

Interface no tema claro. O tema e o idioma da interface podem ser alterados no aplicativo ou seguir o sistema.

| 7stems · Chinês simplificado | 7stems · English | Erhu · Chinês simplificado | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="Janela principal do 7stems (chinês simplificado)"> | <img src="screenshots/7stems-en.png" width="210" alt="Janela principal do 7stems (English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Janela principal do Erhu (chinês simplificado)"> | <img src="screenshots/erhu-en.png" width="210" alt="Janela principal do Erhu (English)"> |

<details>
<summary>Mostrar o painel de áudio espacial do 7stems expandido (chinês simplificado / English)</summary>

| Chinês simplificado | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="Áudio espacial do 7stems (chinês simplificado)"> | <img src="screenshots/spatial-en.png" width="360" alt="Áudio espacial do 7stems (English)"> |

</details>

## Versão atual

- Windows x64 (Windows 10 1809 ou posterior / Windows 11), WPF (.NET 8) + mecanismo de inferência nativo local (GPU via Vulkan / CPU).
- Modelos disponíveis: **7stems** (vocal, baixo, bateria, outros instrumentos, guitarra elétrica, violão, piano) e **Erhu** (erhu / acompanhamento).
- O modo GPU executa os modelos 7stems e Erhu. O modo CPU executa os modelos complementares leves SCNet para 7stems e Erhu; a qualidade é um pouco menor e a velocidade mais lenta, e as configurações recomendam usar a GPU.
- Se a GPU não der conta, o motor reduz a carga automaticamente em níveis; se nem o nível mais leve bastar, ele muda para o modelo complementar de CPU sem ajuste manual.
- Interface em 11 idiomas, tema claro/escuro (segue o sistema) e idioma que segue o sistema; a página Sobre abre na primeira execução e é preciso marcar a caixa para concordar com a licença comunitária dos modelos antes de entrar na janela principal; o visualizador de licenças fica nas configurações; links para o site oficial e aplicativos móveis no rodapé das configurações.
- Este repositório inclui o **código-fonte** e os pesos dos modelos em `models/`; o instalador oficial com os pesos incluídos está disponível em **Releases**.

## Requisitos do sistema

- Windows 10 1809 (build 17763) ou posterior / Windows 11, x64.
- Requer um processador x64 com suporte a AVX2 e FMA.
- Modo GPU: placa de vídeo dedicada compatível com Vulkan e drivers atualizados; os modelos 7stems e Erhu de alta qualidade são executados no modo GPU.
- Mínimo para o modo CPU: processador x64 recente da classe 8 núcleos / 16 threads ou superior (Intel Core i7-12700 / AMD Ryzen 7 5800X ou superior; notebooks: Intel Core i7-12700H / AMD Ryzen 7 6800H ou superior). Notebooks antigos de dois núcleos, quatro núcleos ou baixo consumo não atendem aos requisitos em tempo real do modo CPU; use um dispositivo com GPU dedicada compatível com Vulkan.
- Memória: 8 GB mínimo, 16 GB recomendados; o desempenho real depende da GPU/driver e do modelo selecionado.

## Download e uso

Baixe `KoreLive-Windows-x64-Setup-1.0.1.exe` em GitHub Releases. O instalador inclui o runtime, uma cópia do instalador do driver VB-CABLE (instalado somente se esse driver de áudio virtual estiver ausente) e os pesos dos modelos licenciados. Na primeira execução, leia e marque a caixa para concordar com a licença comunitária dos modelos na página Sobre para continuar. Há mais separação de instrumentos para celular (vocais, guitarra, baixo, bateria, piano, dizi, erhu, guzheng, guqin, pipa, hulusi, suona, xiao, yangqin, saxofone, acordeão, clarinete, handpan, gaita, harpa, trompete, flauta) disponível no nosso site oficial.

Site oficial: <https://www.korepocket.com/> · Contato: <support@korepocket.com>

## Compilar a partir do código-fonte

Antes de compilar, verifique se os pesos `.gguf` estão incluídos em `models/` (nomes, tamanhos e SHA-256 em [models/README.md](../models/README.md)). Ambiente e passos de compilação: [windows/README.md](../windows/README.md).

```powershell
.\windows\publish.ps1
```

Requer Visual Studio 2022+ (Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK e Inno Setup 6. O script baixa e verifica VB-CABLE, Eigen, OpenBLAS e outras dependências das fontes oficiais; a compilação usa os arquivos de modelo incluídos no repositório.

## Licença e limites

| Item | Licença | Observações |
| --- | --- | --- |
| Código-fonte do aplicativo, adaptação do mecanismo, scripts de compilação | [MIT](../LICENSE) | Uso, modificação, redistribuição e uso comercial livres |
| Componentes de terceiros incluídos no instalador pré-compilado | Suas respectivas licenças | Veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) e `../windows/licenses/` |
| Pesos dos modelos Kore Live 7stems / Erhu / SCNet | Licença de Modelos Comunitários Kore 1.0 | **Não é uma licença de código aberto**; a versão em chinês prevalece. Gratuita para pessoas físicas (inclui anúncios em plataformas, doações, assinaturas e divisão de receita); organizações e uso comercial exigem autorização por escrito; proibidos redistribuição de pesos, serviços on-line de separação e treinamento de modelos concorrentes. Texto completo em `../licenses/models/zh-Hans.txt` e outras 10 traduções |

A licença dos modelos e a licença do código são independentes; antes de usar este projeto em um produto ou serviço comercial, verifique se ambas cobrem seu uso.

## Agradecimentos

- [Separatit](https://github.com/open-string/Separatit) (© 2026 Yihui Xiong, MIT) e seus projetos upstream [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) e outros trabalhos de código aberto.
- VB-CABLE da [VB-Audio](https://vb-audio.com/).
- Todos os modelos foram treinados/adaptados por este projeto; os pesos são distribuídos com o repositório sob a Licença de Modelos Comunitários Kore 1.0.
