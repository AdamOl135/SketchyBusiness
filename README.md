# Scrubble With Friends

Multiplayer drawing-and-guessing game (Unity 6, URP, Netcode for GameObjects) for Steam.
Players host their own lobbies; there are no developer-run servers.

## Project layout

```
Assets/_Project/
  Scripts/Core        Scrubble.Core        IDs, text sanitizing (no engine networking)
  Scripts/Networking  Scrubble.Networking  INetworkSession, NGO session, transports, identity, approval
  Scripts/Drawing     Scrubble.Drawing     stroke data, batching, smoothing, render-texture canvas, input
  Scripts/Gameplay    Scrubble.Gameplay    NetworkBehaviours: drawer role, canvas sync, late-join history
  Scripts/UI          Scrubble.UI          connection panel, toolbar, debug overlay
  Scripts/Editor      Scrubble.Editor      Tools > Scrubble > Build Phase 1 Scene
  Tests/EditMode      Scrubble.Tests.EditMode
  Config/             SessionConfig, DrawingConfig, ColorPalette (all tunables)
  Input/              Scrubble.inputactions
```

Gameplay and UI only talk to `INetworkSession`; the transport is chosen by a
`TransportConfiguratorBehaviour` on the NetworkManager prefab (direct IP now, Steam in Phase 2).

## Running locally

- Open `Assets/_Project/Scenes/Main.unity` and press Play. Click **Host**.
- `Tools > Scrubble > Build Phase 1 Scene` regenerates the scene and prefab (config assets are kept).
- Debug overlay: **F3** toggles it, **F4** (host) passes the drawer role to the next player.
- Drawing hotkeys: **E** eraser, **[ / ]** brush size.

### Multiple clients

- **Built client + Editor:** build Windows (Development), host in the Editor, then run
  `ScrubbleWithFriends.exe -name Bob -join 127.0.0.1:7777 -screen-fullscreen 0`.
- **LAN:** the host's panel lists its LAN addresses; join with `<that ip>:7777`.
  Windows Firewall asks once to allow the app on private networks.
- **Multiplayer Play Mode:** Window > Multiplayer > Multiplayer Play Mode, enable a virtual player,
  host in one window and join `127.0.0.1` from the other.

Launch flags (builds only): `-host`, `-join <ip[:port]>`, `-name <name>`.

## Tests

Window > General > Test Runner > EditMode > Run All (or `unity test . --mode EditMode`).
