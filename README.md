# Scrubble With Friends

Multiplayer drawing-and-guessing game (Unity 6, URP, Netcode for GameObjects) for Steam.
Players host their own lobbies; there are no developer-run servers. Until the Steam phase, the only
transport is a direct connection (join code / IP + port, plus LAN discovery).

## Project layout

```
Assets/_Project/
  Scripts/Core        Scrubble.Core        IDs, text sanitizing, launch args, typing focus, player settings,
                                           appearance + accessory catalog, localization lookups (Loc)
  Scripts/Game        Scrubble.Game        match rules (pure C#): state machine, words, guesses, hints, chat filter,
                                           scoring (ScoreRules, ScoreBoard), sabotage rules (ledger, referee, log)
  Scripts/Networking  Scrubble.Networking  INetworkSession, NGO session, transports, join codes, LAN discovery, scene flow
  Scripts/Drawing     Scrubble.Drawing     stroke data, batching, smoothing, render-texture canvas, input, gamepad cursor
  Scripts/Gameplay    Scrubble.Gameplay    NetworkBehaviours: match controller/state/roster/chat, drawing sync, drawer role,
                                           sabotage controller (throws, host hit test, pickups)
  Scripts/World       Scrubble.World       3D theater: mecha-chameleon avatars (look, eyes, preview, animation, name tags), spawning,
                                           host bounds guard, drawer podium, cameras, score popups, game-over stage ceremony,
                                           sabotage aim/projectiles/pickups/shake, sound effects (SfxPlayer)
  Scripts/UI          Scrubble.UI          menu, lobby, HUD, player list, chat, overlays, splat overlay, settings, customize,
                                           UI theme, gamepad navigation, localized labels
  Scripts/Editor      Scrubble.Editor      Tools > Scrubble > Build Scenes, Tools > Scrubble > Set Up Localization
  Tests/EditMode      Scrubble.Tests.EditMode
  Content/            word packs (Words/<lang>/*.txt) and chat filter lists (Filters/<lang>.txt)
  Config/             SessionConfig, DrawingConfig, ColorPalette, MatchRulesConfig, SabotageConfig, UiTheme,
                      AccessoryCatalog, CameraRigConfig, AvatarConfig (all tunables)
  Localization/       Unity Localization settings, English locale, "UI" string table (all player-facing text)
  Prefabs/Accessories one prefab per accessory (append new ones to AccessoryCatalog; never reorder)
  Scenes/             Bootstrap (persistent NetworkManager) -> Menu -> Game
```

Game rules live in `Scrubble.Game` and only know `PlayerId`s. Gameplay and UI only talk to
`INetworkSession`; the transport is chosen by a `TransportConfiguratorBehaviour` on the NetworkManager prefab.

## Running locally

- Open `Assets/_Project/Scenes/Bootstrap.unity` and press Play (Menu/Game also work: they load Bootstrap first).
- Host a game, share the join code from the lobby, press Start when everyone is ready.
- `Tools > Scrubble > Build Scenes` regenerates the three scenes and the NetworkManager prefab
  (config and content assets are kept). Hand edits to the scenes are lost when it runs.
- The Game scene is a 3D theater: the canvas is the big screen on stage, players walk around the audience floor,
  and the drawer is moved to the podium (camera framed on the screen) for their turn.
- Scoring: correct guesses earn 100–300 by time left (+50 for the first guess); the drawer earns 50% of what the
  guessers earned that turn. Players who guessed are marked *Saboteur* for the rest of the turn (sabotage actions
  arrive in Phase 5). At game over the top three are placed on the gold/silver/bronze stage blocks.
  Tunables: `MatchRulesConfig` > Scoring.
- Sabotage (saboteurs only): a crosshair is always shown. Pick an item with **1-4** or **Q** (gamepad RB / LB):
  1 tomato, 2 poop, 3 shake bomb, 4 baseball bat. **Left click** (RT) uses it, **hold right mouse** (LT) aims
  (over-the-shoulder view, zoomed in first person). 3 tomatoes, 2 poop and 1 shake bomb per turn, 3 s between throws.
  - Tomato: a semi-transparent splat over ~40% of the victim's screen (stacks; drips off in ~10 s; **R** / Y wipes a
    chunk per press). Shake bomb: shakes their view for 1-2 s, then they can't be shaken again for 4 s.
  - Poop: a brown splat on the victim's screen (drips ~13 s, wipe with **R**) and a green stink cloud where it lands
    (12 s, 2.5 m wide, 3 m tall, visible to everyone, max 4 at once). Standing in it tints and hazes your view and
    makes you cough. Poop-pile pickups give one extra poop.
  - Baseball bat: ONE bat per game, lying on the map; anyone but the drawer can pick it up (**E** / X) but only
    saboteurs can swing it (left click / RT, ~2 m reach, 1.5 s between swings, breaks after 3 hits). A hit knocks the
    victim ~3 m sideways and down; they are out of control for 4 s (slow-blink eyelids) and can't be hit again until
    4 s after getting up. **G** (D-pad left) drops the bat; it returns to the map when the turn ends, and a broken bat
    reappears after 30 s.
  Only players still guessing are affected; the drawer and the canvas never are (the drawer does see stink clouds).
  Anyone but the drawer can pick up props on the floor (**E** / X) for extra tomatoes (max 3); a taken pickup
  reappears at a random spot 20 s later. The host picks Sabotage Normal / Low / Off in the lobby.
  Tunables: `SabotageConfig`. The host keeps a log of who threw at whom (`SabotageController.ServerLog`).
- **Customize** (menu, and the lobby): any RGB colour (R/G/B sliders, hex code, presets) and an accessory, with a
  3D preview. Saved in `player-settings.json`; the host validates it and shares it through the roster, and it can be
  changed in the lobby. Avatars, the player list, chat names and name tags use the chosen colour.
- **Settings** (menu and in-game top bar): Audio (master, music, effects, interface), Controls (mouse/stick
  sensitivity, first-person field of view, invert Y), Display (window mode, resolution, vsync, frame rate limit
  30-240 when vsync is off, quality, UI scale) and Accessibility (screen shake:
  off replaces shakes with a still edge pulse). Changes apply live and are saved on Close to `player-settings.json`.
- **Look of the UI:** `Config/UiTheme` holds colours and the font (applied live) and the gameplay HUD sizes (applied
  by Build Scenes). The gameplay HUD is compact: slim top bar, small player list, see-through chat in the corner.
- **Text / languages:** every player-facing string is in the "UI" string table (Window > Asset Management >
  Localization Tables). To add a language: add a Locale in Localization Settings and fill in its column; code looks
  text up by key (`MatchText`, `SessionMessages`, `Loc.Get`), and a test fails if a key is missing.
- Controls: **WASD** move, **Shift** sprint (stamina bar: about 4 s, locks out at empty until 25% is back),
  **Space** jump, **mouse** look (no button needed), **scroll** zoom (third person), **F** look at the screen,
  **Enter** chat, **Tab** frees/locks the cursor (the lobby starts free), **Esc** pause menu (or leaves chat),
  **F1** / View shows the controls line during play.
- **View rule:** the host picks First or Third person before creating the lobby (button next to Host a game; also in
  the lobby settings). In first person you see only your arms. The drawer is always first person: the camera sits at
  their avatar's eyes on the podium, looking up at the screen, and the cursor draws as before.
- Gamepad: menus and dialogs take focus automatically (stick / D-pad, A select, B back); **D-pad down** enters the
  lobby panel or the drawing toolbar, **B** leaves it; **Start** opens the pause menu; **L3** sprints. The drawer draws with the left stick cursor and **RT**; bumpers
  change brush size, X toggles the eraser. Prompts switch between keyboard and gamepad wording.
- Debug overlay: **F3**. Drawing hotkeys: **E** eraser, **[ / ]** brush size (ignored while typing in chat).
- Tip: set *Preferences > General > Script Changes While Playing* to *Recompile After Finished Playing*;
  Netcode sessions do not survive a domain reload.

### Multiple clients

- **Built client + Editor:** build Windows (Development), host in the Editor, then run
  `ScrubbleWithFriends.exe -name Bob -join <join code> -ready -screen-fullscreen 0`.
- **LAN:** clients see the host under "Games on your network" and can click to join.
  Windows Firewall asks once to allow the app on private networks.
- **Internet without Steam:** the host forwards UDP port 7777 and picks/enters its public IP in the lobby's
  address box so the join code points to it.
- **Multiplayer Play Mode:** Window > Multiplayer > Multiplayer Play Mode, enable a virtual player.

Launch flags (builds only): `-host`, `-join <code or ip[:port]>`, `-name <name>`, `-ready`, and for testing
`-color RRGGBB` / `-accessory N` (override the saved look; 0 = none, 1-4 = catalog order).

Host lobby settings and custom words are saved to `host-preferences.json` in the persistent data folder.
Player builds also build the Addressables content the string tables live in (set by Tools > Scrubble > Set Up Localization).

## Tests

Window > General > Test Runner > EditMode > Run All (or `unity test . --mode EditMode`).
