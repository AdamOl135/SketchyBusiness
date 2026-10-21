# Scrubble With Friends

Multiplayer drawing-and-guessing game (Unity 6, URP, Netcode for GameObjects) for Steam.
Players host their own lobbies; there are no developer-run servers. Until the Steam phase, the only
transport is a direct connection (join code / IP + port, plus LAN discovery).

## Project layout

```
Assets/_Project/
  Scripts/Core        Scrubble.Core        IDs, text sanitizing, launch args, typing focus
  Scripts/Game        Scrubble.Game        match rules (pure C#): state machine, words, guesses, hints, chat filter,
                                           scoring (ScoreRules, ScoreBoard), sabotage rules (ledger, referee, log)
  Scripts/Networking  Scrubble.Networking  INetworkSession, NGO session, transports, join codes, LAN discovery, scene flow
  Scripts/Drawing     Scrubble.Drawing     stroke data, batching, smoothing, render-texture canvas, input
  Scripts/Gameplay    Scrubble.Gameplay    NetworkBehaviours: match controller/state/roster/chat, drawing sync, drawer role,
                                           sabotage controller (throws, host hit test, pickups)
  Scripts/World       Scrubble.World       3D theater: avatars (egg body, motor, animation, name tags), spawning,
                                           host bounds guard, drawer podium, cameras, score popups, game-over stage ceremony,
                                           sabotage aim/projectiles/pickups/shake, placeholder sound effects
  Scripts/UI          Scrubble.UI          menu, lobby, HUD, player list, chat, overlays, splat overlay, settings (placeholder look)
  Scripts/Editor      Scrubble.Editor      Tools > Scrubble > Build Scenes
  Tests/EditMode      Scrubble.Tests.EditMode
  Content/            word packs (Words/<lang>/*.txt) and chat filter lists (Filters/<lang>.txt)
  Config/             SessionConfig, DrawingConfig, ColorPalette, MatchRulesConfig, SabotageConfig (all tunables)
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
- Sabotage (saboteurs only): **hold right mouse** to aim (crosshair), **left click** throws a tomato, **Q** a shake
  bomb (gamepad: hold LT, RT / LB). 3 tomatoes + 1 shake bomb per turn, 3 s between throws. A tomato splats the
  victim's whole screen (stacks; drips off in ~10 s; **R** / Y wipes a chunk per press); a shake bomb shakes their
  view for 1-2 s, then they can't be shaken again for 4 s. Only players still guessing are affected; the drawer and
  the canvas never are. Anyone but the drawer can pick up props on the floor (**E** / X) for extra tomatoes (max 3);
  a taken pickup reappears at a random spot 20 s later. The host picks Sabotage Normal / Low / Off in the lobby.
  Tunables: `SabotageConfig`. The host keeps a log of who threw at whom (`SabotageController.ServerLog`).
- **Settings** (menu and in-game top bar) > Accessibility > Screen shake: off replaces shakes with a still edge pulse.
  Saved per player in `player-settings.json`.
- Controls: **WASD** move, **Space** jump, **hold right mouse** to look (gamepad: sticks, A to jump),
  **scroll** zoom, **F** look at the screen, **Enter** jump into chat, **Esc** leave chat.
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

Launch flags (builds only): `-host`, `-join <code or ip[:port]>`, `-name <name>`, `-ready`.

Host lobby settings and custom words are saved to `host-preferences.json` in the persistent data folder.

## Tests

Window > General > Test Runner > EditMode > Run All (or `unity test . --mode EditMode`).
