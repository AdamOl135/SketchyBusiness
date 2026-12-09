# Third-Party Licenses and Asset Credits

**Scrubble With Friends** is licensed under the [GNU General Public License v3.0](LICENSE) (Copyright (C) 2026 Adam Oroszi and Tobija Sachse).

This repository also includes or references third-party fonts, models, audio clips, and Unity packages governed by their own licenses.

## Bundled Open-Source and Free Assets

| Asset / Folder | Source | License |
| :--- | :--- | :--- |
| `Assets/_Project/Art/Props/Kenney` | [Kenney Furniture Kit 2.0](https://kenney.nl/assets/furniture-kit) (48 models) | CC0 1.0 Universal (`Assets/_Project/Art/Props/Kenney/LICENSE-Kenney-Furniture.txt`) |
| `Assets/_Project/Audio/Sfx` (Kenney clips) | [Kenney Impact Sounds & Interface Sounds](https://kenney.nl/assets) | CC0 1.0 Universal (`Assets/_Project/Audio/Sfx/LICENSE-Kenney.txt`) |
| `Assets/_Project/Art/Fonts/MadimiOne-Regular.ttf` | [Madimi One](https://fonts.google.com/specimen/Madimi+One) (Google Fonts) | SIL Open Font License 1.1 (`Assets/_Project/Art/Fonts/OFL-MadimiOne.txt`) |

## Project-Supplied Models and Audio

The following assets were supplied directly by the project authors and are included in this repository under the project's distribution terms (note any source attributions below):

| Asset / Folder | Description | Attribution / Notes |
| :--- | :--- | :--- |
| `Assets/Syringe_With_Water` | Sleep needle pickup 3D model and URP shader | Project author asset (see `Assets/Syringe_With_Water/DESCRIPTION_UNITY.md`) |
| `Assets/StylizedFlasks` | Strength serum / flask 3D models and materials | Project author supplied (verify redistribution terms if forked commercially) |
| `Assets/_Project/Audio/Sfx/BatSwing.mp3` | Bat swing whoosh sound | "swing whoosh weapon 4" by floraphonic (Pixabay Content License) |
| `Assets/_Project/Audio/Sfx` (`PoopHit`, `BatHit`, `Footstep`, `GameOver`, `TomatoHit`, `Cough`) | Gameplay sound effects | Project author supplied |
| `Assets/_Project/Audio/Music/scrubble1.mp3` | Looping background music track | Project author supplied |
| `Assets/_Project/Art/Textures`, `Assets/_Project/Art/Generated`, `Assets/_Project/Scripts/Editor/Art` | Procedurally generated meshes, textures, and emote icons | Project's own (GPL-3.0) |

## Optional Unity Asset Store Map Packs (Not Included in Git)

Three optional extra arenas rely on Unity Asset Store packs governed by the **Unity Asset Store EULA**. Because that license does not allow redistributing raw packs in a public repository, their folders are excluded via `.gitignore`.

The game compiles and runs out of the box with the **Grand Theater** map. To unlock the extra arenas locally, import the corresponding pack from your Unity Asset Store library and run **Tools > Scrubble > Build Scenes**:

| Arena | Asset Store Pack | Ignored Folder |
| :--- | :--- | :--- |
| Sci-Fi Hangar | "Sci-Fi Construction Kit Modular" by Sickhead Games | `Assets/SciFi Warehouse Kit` |
| Colonial Ship | "Colonial Ship" by Nokobot | `Assets/Nokobot` |
| Village Green | "RPG Poly Pack - Lite" | `Assets/RPGPP_LT` |

## Unity Engine and UPM Packages

This project uses **Unity 6000.6.4f1** and official Unity Registry packages declared in `Packages/manifest.json` (Universal Render Pipeline, Netcode for GameObjects, Unity Transport, Input System, Unity Localization, TextMeshPro, and Unity Test Framework), each subject to the Unity Companion License or Unity Software Terms of Service.
