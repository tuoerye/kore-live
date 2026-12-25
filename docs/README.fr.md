# <img src="assets/kore-logo.png" width="44" height="44" alt="Kore Live logo"> Kore Live

[简体中文](../README.md) | [繁體中文](README.zh-Hant.md) | [English](README.en.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Español](README.es.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Русский](README.ru.md) | [Português](README.pt-BR.md) | [العربية](README.ar.md)

**Séparez une chanson pour l'écouter autrement.** Kore Live est une application de bureau Windows de séparation de sources musicales locale et en temps réel : elle décompose la chanson en cours de lecture en sept pistes instrumentales, à remixer instantanément avec faders, mute et solo. Toute l'inférence s'exécute sur votre machine ; aucun audio n'est envoyé en ligne.

**[Télécharger l'installateur Windows x64](https://github.com/tuoerye/kore-live/releases/download/v1.0.1/KoreLive-Windows-x64-Setup-1.0.1.exe)** · [Notes de version](https://github.com/tuoerye/kore-live/releases/latest) · [Site officiel](https://www.korepocket.com/)

| Plateforme | Modèles de séparation | Exécution | Licence |
| --- | --- | --- | --- |
| Windows 10 1809+ / 11 · x64 | **7stems** (7 pistes) · **Erhu** (erhu / accompagnement) | Inférence locale · GPU Vulkan ou CPU · aucun envoi audio | Code MIT · poids sous Licence communautaire des modèles 1.0 |

Latence mesurée (Core Ultra 7 265K + RTX 4070 SUPER) : la latence de sortie en mode GPU est d'environ 0,34 s (p95 par étape d'environ 36–49 ms) ; en mode CPU, d'environ 1,47–1,54 s (p95 par étape d'environ 0,41–0,47 s). Les deux maintiennent 1,0x en temps réel ; voir [performances mesurées](performance.md).

Guide agents [AGENTS.md](../AGENTS.md) · Résumé lisible par machine [llms.txt](../llms.txt) · Liste des modèles [models/models.json](../models/models.json) · Poids et empreintes [models/README.md](../models/README.md) · Compiler depuis les sources [windows/README.md](../windows/README.md) · Licence des modèles [MODEL_LICENSE.md](MODEL_LICENSE.md) · CLI / MCP local [mcp-server.md](mcp-server.md)

> Le code source est sous licence MIT. Les poids des modèles relèvent de la Kore Community Model License 1.0 (gratuit pour un usage personnel, usage commercial soumis à autorisation). Voir [MODEL_LICENSE.md](MODEL_LICENSE.md).

## Aperçus

Interface en thème clair. Le thème et la langue de l’interface peuvent être modifiés dans l’application ou suivre le système.

| 7stems · Chinois simplifié | 7stems · English | Erhu · Chinois simplifié | Erhu · English |
| --- | --- | --- | --- |
| <img src="screenshots/7stems-zh-Hans.png" width="210" alt="Fenêtre principale 7stems (chinois simplifié)"> | <img src="screenshots/7stems-en.png" width="210" alt="Fenêtre principale 7stems (English)"> | <img src="screenshots/erhu-zh-Hans.png" width="210" alt="Fenêtre principale Erhu (chinois simplifié)"> | <img src="screenshots/erhu-en.png" width="210" alt="Fenêtre principale Erhu (English)"> |

<details>
<summary>Afficher le panneau Audio spatial 7stems déployé (chinois simplifié / English)</summary>

| Chinois simplifié | English |
| --- | --- |
| <img src="screenshots/spatial-zh-Hans.png" width="360" alt="Audio spatial 7stems (chinois simplifié)"> | <img src="screenshots/spatial-en.png" width="360" alt="Audio spatial 7stems (English)"> |

</details>

## Version actuelle

- Windows x64 (Windows 10 1809 ou ultérieur / Windows 11), WPF (.NET 8) + moteur d'inférence natif local (GPU via Vulkan / CPU).
- Modèles disponibles : **7stems** (voix, basse, batterie, autres instruments, guitare électrique, guitare acoustique, piano) et **Erhu** (erhu / accompagnement).
- Le mode GPU exécute les modèles 7stems et Erhu. Le mode CPU exécute les modèles complémentaires légers SCNet pour 7stems et Erhu ; la qualité est légèrement inférieure et la vitesse plus lente, et les paramètres recommandent d'utiliser le GPU.
- Si le GPU n’y arrive pas, le moteur réduit automatiquement sa charge par paliers ; si le palier le plus léger ne suffit pas, il bascule sur le modèle complémentaire CPU sans réglage manuel.
- Interface en 11 langues, thème clair/sombre (suit le système) et langue suivant le système ; la page À propos s'ouvre au premier lancement et vous devez cocher la case pour accepter la licence communautaire des modèles avant d'accéder à la fenêtre principale ; le lecteur de licence est disponible dans les paramètres ; liens vers le site officiel et les applications mobiles en bas des paramètres.
- Ce dépôt contient le **code source** et les poids des modèles dans `models/` ; l'installateur officiel avec les poids intégrés est disponible dans **Releases**.

## Configuration requise

- Windows 10 1809 (build 17763) ou ultérieur / Windows 11, x64.
- Nécessite un processeur x64 prenant en charge AVX2 et FMA.
- Mode GPU : carte graphique dédiée compatible Vulkan et pilotes à jour ; les modèles 7stems et Erhu de haute qualité fonctionnent en mode GPU.
- Minimum pour le mode CPU : un processeur x64 récent de classe 8 cœurs / 16 threads ou supérieur (Intel Core i7-12700 / AMD Ryzen 7 5800X ou plus ; ordinateurs portables : Intel Core i7-12700H / AMD Ryzen 7 6800H ou plus). Les anciens ordinateurs portables double cœur, quatre cœurs ou basse consommation ne respectent pas les exigences temps réel du mode CPU ; utilisez plutôt un appareil doté d'un GPU dédié compatible Vulkan.
- Mémoire : 8 Go minimum, 16 Go recommandés ; le fonctionnement réel dépend du GPU/pilote et du modèle choisi.

## Téléchargement et utilisation

Téléchargez `KoreLive-Windows-x64-Setup-1.0.1.exe` depuis GitHub Releases. L'installateur inclut le runtime, une copie de l'installateur du pilote VB-CABLE (installé uniquement si ce pilote audio virtuel est absent) et les poids des modèles sous licence. Au premier lancement, lisez et cochez la case pour accepter la licence communautaire des modèles sur la page À propos afin de continuer. Découvrez plus de solutions de séparation d'instruments pour mobile (voix, guitare, basse, batterie, piano, dizi, erhu, guzheng, guqin, pipa, hulusi, suona, xiao, yangqin, saxophone, accordéon, clarinette, handpan, harmonica, harpe, trompette, flûte) sur notre site officiel.

Site officiel : <https://www.korepocket.com/> · Contact : <support@korepocket.com>

## Compiler depuis les sources

Avant de compiler, vérifiez que les poids `.gguf` sont présents dans `models/` (noms, tailles et SHA-256 dans [models/README.md](../models/README.md)). Environnement et étapes de compilation : [windows/README.md](../windows/README.md).

```powershell
.\windows\publish.ps1
```

Nécessite Visual Studio 2022+ (Desktop development with C++), CMake, .NET 8 SDK, Vulkan SDK et Inno Setup 6. Le script télécharge et vérifie VB-CABLE, Eigen, OpenBLAS et d'autres dépendances depuis leurs sources officielles ; la compilation utilise les fichiers de modèle inclus dans le dépôt.

## Licence et limites

| Élément | Licence | Remarques |
| --- | --- | --- |
| Code source de l'application, adaptation du moteur, scripts de compilation | [MIT](../LICENSE) | Utilisation, modification, redistribution et usage commercial libres |
| Composants tiers inclus dans l'installateur précompilé | Leurs licences respectives | Voir [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) et `../windows/licenses/` |
| Poids des modèles Kore Live 7stems / Erhu / SCNet | Kore Community Model License 1.0 | **Pas une licence open source** ; la version chinoise fait foi. Gratuit pour les particuliers (publicités sur plateformes, dons, abonnements et partage de revenus inclus) ; les organismes et l'usage commercial nécessitent une autorisation écrite ; redistribution des poids, services de séparation en ligne et entraînement de modèles concurrents interdits. Texte complet dans `../licenses/models/zh-Hans.txt` et 10 autres traductions |

La licence des modèles et celle du code sont indépendantes ; avant d'utiliser ce projet dans un produit ou service commercial, vérifiez que les deux couvrent votre usage.

## Remerciements

- [Separatit](https://github.com/open-string/Separatit) (© 2026 Yihui Xiong, MIT) et ses projets amont [SubRoformer](https://github.com/ArchiMickey/SubRoformer), [ggml](https://github.com/ggml-org/ggml), [SCNet](https://github.com/starrytong/SCNet) et d'autres travaux open source.
- VB-CABLE de [VB-Audio](https://vb-audio.com/).
- Tous les modèles ont été entraînés/adaptés par ce projet ; les poids sont distribués avec le dépôt sous la Kore Community Model License 1.0.
