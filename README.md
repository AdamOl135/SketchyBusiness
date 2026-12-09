<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="media/logo-dark.png" />
    <source media="(prefers-color-scheme: light)" srcset="media/logo.png" />
    <img src="media/logo.png" alt="Sketchy Business" width="520" />
  </picture>
</p>

<p align="center">
  <strong>Draw fast. Guess faster. Sabotage everyone else.</strong><br/>
  An open-source 3D multiplayer drawing, guessing, and sabotage party game built with Unity 6, URP, and Netcode for GameObjects.
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPLv3-ffd23e.svg?style=for-the-badge" alt="License: GPL-3.0" /></a>
  <img src="https://img.shields.io/badge/Unity-6000.6.4f1-281c42.svg?style=for-the-badge&logo=unity" alt="Unity 6000.6.4f1" />
  <img src="https://img.shields.io/badge/Players-2%20to%2012-f24c47.svg?style=for-the-badge" alt="2 to 12 Players" />
  <img src="https://img.shields.io/badge/Languages-EN%20%7C%20DE-4cd49b.svg?style=for-the-badge" alt="English and German" />
</p>

<p align="center">
  <img src="media/hero.jpg" alt="Sketchy Business stage showcase" width="100%" />
</p>

---

## About the Game

**Sketchy Business** takes the classic drawing-and-guessing party game into a 3D arena for **2 to 12 players**. One player steps up to the stage podium and draws the secret word on a giant 4:3 screen while everyone else walks around the arena and types guesses.

The twist: **the moment you guess the word correctly, you become a Saboteur for the rest of the turn.** Grab pickups spawning across the floor and mess with everyone still trying to guess using chainsaws, baseball bats, tomatoes, poop stink clouds, strength serums, neck bombs, sleep needles, and confusion potions.

Players host their own peer-hosted lobbies over **LAN discovery** or **Direct IP / join codes** with zero central servers required.

## Screenshots

<table>
  <tr>
    <td width="50%">
      <img src="media/02-drawing.jpg" alt="Live 3D drawing in Grand Theater" />
      <p align="center"><strong>Live 3D Stage Drawing</strong> (Grand Theater)</p>
    </td>
    <td width="50%">
      <img src="media/03-sabotage.jpg" alt="Mid-round sabotage mayhem" />
      <p align="center"><strong>Sabotage Mayhem</strong> (Bat, Chainsaw, Tomatoes &amp; Splats)</p>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="media/04-ship.jpg" alt="Colonial Ship deck" />
      <p align="center"><strong>Colonial Ship</strong> (Paint on the main sail, knock rivals overboard)</p>
    </td>
    <td width="50%">
      <img src="media/05-village.jpg" alt="Village Green meadow" />
      <p align="center"><strong>Village Green</strong> (Sunlit outdoor arena &amp; timber frame)</p>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="media/06-hangar.jpg" alt="Sci-Fi Hangar bay" />
      <p align="center"><strong>Sci-Fi Hangar</strong> (Multi-level catwalks &amp; cargo cover)</p>
    </td>
    <td width="50%">
      <img src="media/07-customize.jpg" alt="Avatar customization" />
      <p align="center"><strong>Avatar Customization</strong> (Full RGB colors &amp; 8 accessories)</p>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="media/01-title.jpg" alt="Animated Grand Theater home screen" />
      <p align="center"><strong>Animated Title Stage</strong></p>
    </td>
    <td width="50%">
      <img src="media/08-podium.jpg" alt="3D Winners' Podium ceremony" />
      <p align="center"><strong>3D Winners' Podium Ceremony</strong></p>
    </td>
  </tr>
</table>

## Features

- **Classic Drawing + 3D Chaos:** Smooth high-rate brush strokes, eraser, paint bucket flood fill, variable brush sizes, letter hints, and typo proximity alerts ("close!").
- **Sabotage Arsenal & Missions:** Pickups trickle in after the first correct guess, with bonus personal Saboteur Missions and collectible coins every round.
- **4 Playable 3D Arenas (plus Random):** Grand Theater, Sci-Fi Hangar, Colonial Ship (with water knockouts), and Village Green.
- **Full Avatar Customization:** Pick any RGB color or swatch plus 8 accessories (Party Hat, Propeller Cap, Robot Antenna, Tiny Top Hat, Glasses, Surgical Mask, Watch, Bow Tie) with a 360-degree interactive preview.
- **Host-Configurable Rules:** Custom round count, draw time, word choices, hint frequency, Sabotage level (Normal / Low / Off), First-Person or Third-Person view mode, chat filter, and custom word lists.
- **Emote Wheel & Winners' Podium:** 8 animated emotes (hold `T` or D-pad up) and a post-match 3D podium ceremony for the top 3 players.
- **Bilingual UI & Full Gamepad Support:** Complete **English** and **German** (`EN` / `DE`) interface, full keyboard/mouse + controller navigation, and an in-game graphics/audio/controls Settings screen.

### Sabotage Arsenal

Only players who have already guessed the word can pick up items (`E` to pick up, `Left Click` / `RT` to use, hold `Right Click` / `LT` to aim, `G` to drop, `R` to wipe splats):

| Item | Effect |
| :--- | :--- |
| **Chainsaw** | Saws off a rival's legs for 5 s (feet drop onto the floor, movement & jump locked) and shrinks them to half size for 8 s. |
| **Baseball Bat** | One bat per match (3 hits); launches rivals sideways and tumbles them out of control for 4 s (or overboard on the Ship). |
| **Tomatoes** | Splats thick tomato pulp across ~40% of the victim's screen until they wipe it off (`R` / `Y`). |
| **Poop** | Brown screen splat plus a 12 s green stink cloud that tints vision and makes nearby guessers cough. |
| **Confusion Potion** | Reverses movement, camera look, and drawing pointer for 8 s. The only sabotage that works on the drawer too. |
| **Strength Serum** | Drink to grow giant arms, lift another player with `E`, and hurl them 12 m away. |
| **Neck Bomb** | 3.5 m blast that tilts victims' cameras 32 degrees sideways for 8 s. |
| **Shake Bomb** | Violently shakes the target's camera (replaces with a still edge pulse if Screen Shake is disabled in Settings). |
| **Sleep Needle** | Blinds one random eye (half the screen goes dark) until the turn ends. |

## Controls

| Action | Keyboard & Mouse | Gamepad |
| :--- | :--- | :--- |
| Move / Sprint / Jump | `WASD` / `Shift` / `Space` | Left Stick / `L3` / `A` |
| Look / Zoom (3rd person) | Mouse / Scroll Wheel | Right Stick |
| Pick up / Drop item | `E` / `G` | `X` / D-pad Left |
| Use / Aim item | Left Click / Hold Right Click | `RT` / Hold `LT` |
| Wipe screen splats | `R` | `Y` |
| Emote wheel | Hold `T` | Hold D-pad Up |
| Chat / Cursor toggle / Lobby | `Enter` / `Tab` / `L` | D-pad Down (toolbar/lobby) |
| Drawing hotkeys | `E` eraser, `B` bucket, `[` `]` size | Left Stick + `RT`, `LB`/`RB`, `X`/`Y` |
| Pause / Controls overlay / Debug | `Esc` / `F1` / `F3` | `Start` / `View` |

## Playing With Friends

Sketchy Business uses direct peer-hosted connections with no central servers:

- **Same Wi-Fi / LAN:** Click **Host Game**. Other players on the same network see the lobby automatically under **Games on your network** and click to join.
- **Over the Internet:** Either forward **UDP port `7777`** on the host's router (enter your public IP in the lobby address box to generate a shareable join code) or use any free virtual LAN tool such as **Tailscale**, **ZeroTier**, or **Radmin VPN**.
- **Command-line flags (builds):**
  ```powershell
  SketchyBusiness.exe -name Alice -host
  SketchyBusiness.exe -name Bob -join <join-code-or-ip:port> -ready -screen-fullscreen 0
  ```
  Optional testing flags: `-color RRGGBB`, `-accessory N` (`0` = none, `1`-`8` = catalog order).

## Building From Source

### Requirements

- **Unity `6000.6.4f1`** (URP, Netcode for GameObjects `2.13.3`)
- Git with **Git LFS** installed (for 3D models and audio under `Assets/`)

### Run in the Unity Editor

1. Clone the repository:
   ```bash
   git clone https://github.com/AdamOl135/SketchyBusiness.git
   ```
2. Open the folder in **Unity `6000.6.4f1`**.
3. Open `Assets/_Project/Scenes/Bootstrap.unity` and press **Play** (`Menu.unity` and `Game.unity` also bootstrap automatically).
4. **Regenerating scenes:** Run **Tools > Scrubble > Build Scenes** to rebuild `Bootstrap`, `Menu`, `Game`, and `NetworkManager.prefab` (map prefabs under `Assets/_Project/Maps/` are preserved).
5. **Running tests:** Open **Window > General > Test Runner > EditMode > Run All** (430+ automated unit and integration tests).

### Optional Asset Store Maps

Out of the box, the repository builds and runs with the **Grand Theater** arena. Three optional extra arenas rely on Unity Asset Store packs that cannot be redistributed in Git and are listed in `.gitignore`:

- **Sci-Fi Hangar:** Import *"Sci-Fi Construction Kit Modular"* into `Assets/SciFi Warehouse Kit`
- **Colonial Ship:** Import *"Colonial Ship"* (Nokobot) into `Assets/Nokobot`
- **Village Green:** Import *"RPG Poly Pack - Lite"* into `Assets/RPGPP_LT`

After importing any of those packs, run **Tools > Scrubble > Build Scenes** (missing packs are skipped cleanly).

### Local Player Builds

When creating a local Windows build, output to `Builds/Phase<N>/SketchyBusiness.exe` and zip the contents directly to `Builds/SketchyBusiness-<N>.zip` (removing older zips). `Builds/` is git-ignored and never committed.

## Project Architecture

```text
Assets/_Project/
  Scripts/Core        Scrubble.Core        IDs, settings, localization (Loc), input scramble, appearance catalog
  Scripts/Game        Scrubble.Game        Pure C# rules (match state machine, words, scoring, sabotage, missions)
  Scripts/Networking  Scrubble.Networking  INetworkSession, NGO session, Direct IP transport, join codes, LAN beacon
  Scripts/Drawing     Scrubble.Drawing     Stroke batching, smoothing, render-texture canvas, flood fill, gamepad cursor
  Scripts/Gameplay    Scrubble.Gameplay    NetworkBehaviours (match, roster, chat, drawing sync, sabotage, missions)
  Scripts/World       Scrubble.World       3D arenas, avatars, cameras, sabotage visuals, audio, podium ceremony
  Scripts/UI          Scrubble.UI          Menu, lobby, HUD, chat, settings, customize, emote wheel, gamepad focus
  Scripts/Editor      Scrubble.Editor      Scene/map builders, localization setup, Cartoonify Map tool
  Tests/EditMode      Scrubble.Tests       430+ EditMode tests covering rules, UI wiring, localization, and maps
  Content/            Word lists and chat filters
  Config/             ScriptableObject tunables (MatchRulesConfig, SabotageConfig, MissionConfig, UiTheme, etc.)
  Localization/       Unity Localization "UI" string tables (English & German)
  Scenes/             Bootstrap -> Menu -> Game
```

Core rules in `Scrubble.Game` are pure C# with explicit timestamps and no MonoBehaviour dependencies. Gameplay and UI communicate only through `INetworkSession`, `ISessionBrowser`, and `LocalIdentityProviderBehaviour`, making it straightforward to plug in custom online relays (such as Unity Relay or Epic Online Services) later.

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and our [Code of Conduct](CODE_OF_CONDUCT.md) before opening a pull request.

## Credits & Third-Party Licenses

Created by **Adam Oroszi** and **Tobija Sachse**.

See [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md) and [Assets/_Project/Art/ASSET-LICENSES.md](Assets/_Project/Art/ASSET-LICENSES.md) for full third-party asset and font credits (Kenney CC0 1.0, Madimi One SIL OFL 1.1, and optional Asset Store packs). Vector logo masters live in `media/brand/`.

## License

Copyright (C) 2026 Adam Oroszi and Tobija Sachse.

This project is free software licensed under the **GNU General Public License v3.0**. See [LICENSE](LICENSE) for the full text.
