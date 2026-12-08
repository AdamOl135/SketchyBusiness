# Scrubble With Friends: handover for agents

Read this first. It records everything the owner ("the user") has decided and asked for in chat, how they want the work run, how the
project is built and tested, and where things stand. `README.md` documents the features and the folder layout; this file documents the
decisions, the working rules and the gotchas that are not obvious from the code.

## 1. The game

A multiplayer drawing-and-guessing game (Skribbl.io style) for **Steam**, played in a 3D world. Unity **6000.6.4f1**, URP (Forward+),
Netcode for GameObjects 2.13.3 (NGO 3.x needs Unity 6000.7), Unity Transport 6.6, Input System, Unity Localization, TextMeshPro, Windows only for v1
(Steam Deck friendly). Project folder: `D:\Scrubble_Game\ScrubbleWithFriends`, GitHub remote `AdamOl135/ScrubbleWithFriends`.

- One player (the **drawer**) draws a secret word on a big in-world screen (a 4:3 canvas); everyone else walks around as an egg-shaped
  "mecha-chameleon" avatar, chats and guesses. Correct guesses score 100-300 points by time left (+50 for the first guess); the drawer earns 50%
  of what the guessers earned that turn (mission bonuses are NOT counted in that share).
- Max 8 players (hard cap 12). The host's machine is the server; **no developer-run servers, ever**. Host leaving ends the session (no host migration in v1).
- Rules are host-configurable in the lobby (rounds, draw time, word choices, hints, etc.); defaults 3 rounds / 80 s / pick 1 of 3 words / 2 letter hints.
  First or third person view is a HOST lobby rule; the drawer is always first person. Sabotage Normal / Low / Off is a host lobby setting.
- Maps (host picks in the lobby, plus Random): **Theater**, **Sci-Fi Hangar**, **Colonial Ship**, **Village Green** (see section 6).
- Languages: English and German (menus and texts; German word list / chat filter later); all player-facing text goes through Unity Localization (table "UI"). Language = `PlayerSettings.Language` (Gameplay page; empty = PC language; the Steam phase should use the Steam language as the first-launch guess instead). **Music**: one track, `Audio/Music/scrubble1.mp3` (supplied by the user, 2:45), looped through every scene by `World/Audio/MusicPlayer` (Bootstrap scene, next to `SfxPlayer`);
  loudness = its inspector `baseVolume` (0.6) x the Music slider in Settings, 2 s fade-in at start. To change the track, replace the file (or assign another clip on `MusicPlayer` in the Bootstrap scene / `AssignMusicTrack` in the builder); files dropped into `Audio/Music` import as streamed Vorbis (`MusicImportSettings`).

## 2. How the user wants the work run (standing rules)

- The user works in **strict phases / iterations**. Never build ahead of what was asked. For anything non-trivial: **ask a batch of questions with
  recommended defaults first, then present a plan and wait for approval**, then implement. The user often says "ask any questions you have".
  They answer through multiple-choice cards, and "you can make different phases if it's too much at once" is an invitation to split the work.
- After **every new implementation** (every feature/gameplay change or phase): run the tests, play-check, **build a player, zip it locally to `Builds/ScrubbleWithFriends-<N>.zip`, delete all previous `ScrubbleWithFriends-*.zip` files,
  commit locally** (also recorded in `AGENTS.md`). Zips are NEVER committed or pushed (`Builds/` is git-ignored; an earlier committed zip hit the Git LFS quota). Current labels: the zip
  number counts up (`-91.zip` is the latest); build folders are `Builds/Phase<N>/`. Zip the contents of `Builds/Phase<N>/` directly at the root of the zip.
- **Push only when the user says so** ("Yes, push phase-6.5c (no zips)"). Never force-push. Ask before pushing again each time.
- **No Steam code until the user says the Steam phase has started** (see section 8). Keep identity abstract: game logic only knows `PlayerId` +
  display name, never an IP or an NGO client id; join code / session address stay abstract; host/join/disconnect stay transport-agnostic.
- Small single-purpose scripts; tunables go in ScriptableObjects/inspector fields (`Config/*.asset`), not constants buried in code; game rules are pure C# in
  `Scrubble.Game` with explicit times so they are unit-testable. Match the surrounding code's comment density and naming.
- **Never edit scripts while Play Mode is running** (domain reload breaks NGO sessions). Stop Play first.
- Verify package/API facts instead of guessing. Report outcomes faithfully (failed tests, skipped steps, things not verified such as "not tested with real clients").
- End every commit message with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>` (use whatever attribution line the session instructs).
- Phase report format used so far: what changed, how to test, known limitations, what is not verified, then the next question (e.g. "push?").

## 3. Roadmap and status

Phases: 1 foundation/drawing, 2 game loop over direct connection, 3 3D theater + avatars, 4 scoring + saboteur status, 5 sabotage effects, 6 art/audio/UI/settings/
controller, 6.5a/b/c (movement+camera, sabotage overhaul, real graphics and maps), **7 Steam integration (NOT started)**, 8 release prep.

Done and pushed on `phase-6.5c` (latest commit `45abb13`; branches phase-1 ... phase-6.5c all exist on origin, `main` is not up to date with them):
FPS counter + dev flags, Sci-Fi Hangar map, Unlimited FPS option, emotes, single inventory slot, Colonial Ship map, missions + coins, the Phase 1-3 batch below
(chat, ship collision fixes, neck bomb, confusion potion), and the item trickle. 385 EditMode tests passed at that point; the suite has grown (414 after the chainsaw).

The last batch the user asked for, all delivered and pushed: half-height chat; coins pay 5 points each; a finished mission is followed by a new one; ship edges/barrels/barrier
fixed; deeper water respawn; the user's bat swing sound; **neck bomb**; **confusion potion**; **items spawn only after the first correct guess**.

Open items / ideas offered but not decided:
- Steam phase (Phase 7). The user asked whether they can still change the game and add music afterwards: yes. Questions to ask first: game name, Steam developer account /
  real App ID (test App ID 480 until then), friend invites vs lobby list. Add a build-version check on join so mismatched versions get "please update".
- Real rigged chameleon model (Phase 6.5c part 2): the user supplies it later into `Assets/_Project/Art/Incoming/`; spec in `docs/ChameleonRigSpec.md`
  (ragdoll with it). Today's avatar is a procedural egg with arms and feet (no neck: the "broken neck" effect leans the body and flops the accessory).
- No deliberate jump-off point on the ship (offered a "walk the plank"). The ship zip is large (about 138 MB); texture compression could shrink it.
- More music (one placeholder track plays for now). More maps later. The user may want `main` brought up to date.
- Nothing has been tested with real second clients in the latest batches (editor play with stand-in fake players only). Say so when reporting.

## 4. Gameplay rules as built (details are in README.md)

- **Saboteur** = a player who has guessed the word, until the turn ends; never the drawer; saboteurs may only hit players still guessing. No avatar appearance change for saboteurs
  (the user rejected that idea). Victims are not told who threw; the host keeps a who-threw-at-whom log.
- **One inventory slot** holding one kind of item at a time (stacks of the same kind; limits: 4 tomatoes, 2 poop, 2 shake bombs, 2 needles, 1 serum, 2 neck bombs, 2 potions, 1 chainsaw;
  tomato pickup gives 2). Items come only from pickups and only after you guessed (`E`; **G** puts the held item away). Left click throws/uses, hold right mouse aims,
  3 s between throws, `R` wipes screen splats.
- Items: tomato (screen splat, 95% opaque and big, drips off in 10 s), poop (brown splat + stink cloud 12 s, max 4 clouds, cough), shake bomb (1-2 s shake, 4 s immunity), one baseball
  bat (3 hits then breaks, knocks the victim sideways, 4 s out of control), sleep needle (one eye goes dark until the turn ends), purple serum (big arms; lift a player with E, throw them 12 m),
  **neck bomb** (thrown, explodes on impact, 3.5 m blast; everyone still guessing in range gets a broken neck for 8 s: view rolls ~32 degrees, avatar leans, then 6 s immunity),
  **confusion potion** (thrown; reverses movement and look for 8 s, mirrors a drawer's drawing pointer, the ONE effect that also works on the drawer, 5 s immunity),
  **chainsaw** (only ONE on the map at a time, 3 charges: left click within ~2.2 m chops a player still guessing, cutting off their feet onto the floor and rooting movement/jumping for 5 s with a countdown banner while camera look and chat stay active, AND shrinks them to half size for 8 s: low camera, 65% walk speed once legs regrow at 5 s,
  5 s immunity; a hit costs a charge, a miss only the 1.2 s cooldown; discarded with G, gone at turn end). Its model and sounds are built in code (`ChainsawMesh`, `PlaceholderClips`) until real ones exist.
- **Item trickle**: the map is empty at the start/end of every turn. After the first correct guess a burst of 6 items/coins appears at once (one per frame, `pickupStartBurst`), then one every 2 s (random by weight), max 12 on the map (oldest makes room),
  an item nobody takes blinks and disappears after 25 s (a put-down bat stays). Taken items are not respawned by a timer. All in `Game/Sabotage/PickupTrickle` + `SabotageConfig` > Pickups.
- **Missions**: every player who guesses gets one random personal mission for the rest of the turn (collect 5 coins, hit 2 with poop, 3 with tomatoes, 2 with the bat, knock a player into the
  water on maps with water; 50-80 bonus points, a new different mission follows at once). Every coin also pays 5 points. `Game/Missions/MissionConfig` asset lists missions/rewards.
- Emotes: hold T (D-pad up), 8 emotes, icon bubble + body animation, host enforces 2 s cooldown. Chat: shared chat/guess box, host-side filter, "close!" at one letter off.
- Sounds: Kenney CC0 packs plus owner-supplied clips (poop hit, bonk, footsteps, win, bat swing = floraphonic whoosh). Missing sounds fall back to generated placeholders in `PlaceholderClips`.

## 5. Code architecture (assemblies under `Assets/_Project/Scripts`)

`Core` (ids, settings, `Loc`, `InputScramble`) <- `Game` (pure rules: match state machine, scoring, `SabotageLedger/Referee/Log/Trickle`, missions) <- `Networking`
(`INetworkSession`, NGO session, join codes, LAN discovery) <- `Drawing` <- `Gameplay` (NetworkBehaviours: `MatchController`, `SabotageController`, `MissionController`, roster, chat, drawing sync)
<- `World` (3D: avatars, motor, camera, maps, sabotage visuals, `SfxPlayer`) <- `UI` <- `Editor` (scene/map builders, tools). Tests in `Assets/_Project/Tests/EditMode`.

Patterns to follow:
- The **host is authoritative**. Clients send requests by RPC (`RequestThrow`, `RequestPickUp`...), the host's `SabotageReferee`/`Ledger` decide, the controller replicates state with
  `NetworkList`s (pickup slots, clouds, carries, serum users, necks, confusions, missions) and broadcast RPCs for one-off events. Every peer renders from replicated state.
- Pickups are **fixed slots** (`PickupState` list); slot layout from `SabotageConfig`: tomatoes, poop, shake bombs, needles, serum, neck bombs, potions, the chainsaw, coins, then the bat (always last).
  Prop variants (`PickupVariants`): 0-2 tomato props, 3 poop, 4 bat, 5 bomb, 6 needle, 7 serum, 8 coin, 9 neck bomb, 10 potion, 11 chainsaw; `PickupVisuals.variantTemplates` is indexed by variant.
- Adding an item touches: `SabotageKind`/`PickupKind`, `SabotageRules`, `SabotageLedger` (+ `SabotageAmmo` field), referee, `NetSabotageAmmo` message, controller (`HasAmmoFor`, slots,
  `VariantForSlot`), `SabotageConfig` (limits, slots, weights), `ItemSelection`/`ItemBar`/`PickupInput`/`MatchText`, `ProjectileVisuals` templates, builder (`ScrubbleSceneBuilder.Sabotage.cs`
  + meshes in `.Items.cs`), localization strings, tests. The neck bomb and potion commits (`9353a6f`, `342f018`) are the template for this. The chainsaw is the template for a MELEE item with a timed replicated effect: `SabotageController.RequestChop/ChopRpc` and
  `referee.TryChop/ResolveChop` copy the needle flow, the `ShrinkState` list copies the neck/confusion lists, `ChainsawVisuals` copies `BatVisuals`, and `ShrinkVisuals` eases avatar scale and camera height on every machine
  (NetworkTransform scale sync is off). Fake players in editor tests are dropped from the referee by `FlushAmmo` (they are not in the session), so pick up, chop and resolve for one in a SINGLE eval call.
- Scene/prefab files are **generated** by `Tools > Scrubble > Build Scenes` (`ScrubbleSceneBuilder*.cs`). Hand edits to scenes are lost; edit the builder. Map prefabs are the exception (section 6).
- Localization: add strings with an eval script calling `Scrubble.EditorTools.ScrubbleLocalizationSetup.AddMissingEnglish(dict, overwrite)` AND `AddMissingTranslations("de", dict, overwrite)` (`LanguageTests` fail when German lacks a key, differs in placeholders/tags, or the board font cannot write the greeting); read with `Loc.Get(key)` / `Loc.Format` / `Loc.GetOr(key, fallback)` / `Loc.TryGet`. `Loc.Get` returns the key for a missing entry. Outside Play Mode `Loc` always reads English (builders and tests). Keep German labels short: several rows are fixed-width (lobby setting names, the Kick button, the chat placeholder); an overflow scan of all active `TMP_Text` (preferred size vs rect) found the tight ones. German words for the word list are NOT done: `TextNormalizer` uses FormD so umlauts fold but the sharp s does not, deal with that when German words are added.
- `World/Avatar/AvatarShowcase` (menu `Tools > Scrubble > Add Avatar Showcase to Selected Character`) poses a character placed in a scene/prefab in the editor: colour, accessory number,
  name tag on/off, live in the Scene view (edit mode only; never on the game's own avatar prefab). Used for menu/trailer pictures.
- The Menu scene is a live title screen (theater + two characters + `TitleScreenDirector` writing "Welcome!" on the board); built by `BuildTitleBackground` in `ScrubbleSceneBuilder.Menu.cs`. `Build()` builds the Game scene before the Menu scene because the menu uses the theater prefab and the game's post-processing profile.
- The home screen text layout comes from the owner's Figma file `SPiel` (https://www.figma.com/design/ubZPwg5gfPQ2MSqYVoIsrK/SPiel, frame 1:4, 1920x1080): title + placeholder logo top left, five entries (Host Game, Join Game, Options, Credits, Quit) down the left in Madimi One, Discord text bottom right; the 3D title animation behind it is the owner's approved video and must stay. The Figma connector cannot browse folders: it needs a file link with a node id. Panels per entry live in `MenuScreen` (`ShowPlay/ShowCredits`); the Discord invite URL is the `discordUrl` field (empty = does nothing).
- **Accessories**: one per player (a byte, 0 = none), 8 in `Config/AccessoryCatalog` (party_hat, propeller_cap, robot_antenna, top_hat, glasses, n95_mask, watch, bow_tie; append only, never reorder). Each entry has an `AccessorySocket` (Head, Face, LeftWrist, Chest); `AvatarRig.SocketFor` finds it (falls back to the head socket) and `AvatarLook` parents the prefab there. The wrist socket is a child of the left arm (the watch swings with it). Prefabs/sockets are generated by `ScrubbleSceneBuilder.Customize.cs` / `.Accessories.cs` / `.Avatar.cs` (socket positions are constants in `.Accessories.cs`). Customize preview: `AvatarPreview` + pure `PreviewTurntable` (auto-spin until dragged by hand via `PreviewDrag` or the right stick; the Spin button resumes it; reopening the panel resets); tests in `AccessoryTests`.
- **Big windows** (UI cleanup iteration C; the user wants every screen as a separate big window in the Settings style): `KitWindow` (in `ScrubbleSceneBuilder.UiKit.cs`) builds the frame (dim, title, Back, framed panel, optional page title and `Content` area) and `KitInputField` the text field; `UI/Common/UiWindow` opens/closes one (Back button, Esc for the window opened LAST only, `hideWhileOpen` for the home screen, `UiWindow.ClosedThisFrame` so one Esc never also toggles pause). Done: Host game (name, live character picture, camera stepper, Host), Join game (name, code + Join, LAN list), Credits, Customize (picture + Spin + Done on the left, colour/accessory on the right; opaque dim because it opens over other windows), Pause (list Resume/Settings/Leave + round and standings, refreshed twice a second; the `CursorController` still owns Esc, so its window has `closeOnEscape` off). `MenuScreen` drives the three menu windows; the character picture is shared with Customize (`CustomizePanel.ShowSavedLook`, `Closed` event). Rows can take a narrower control (`KitRow(..., controlWidth)`) for narrow windows. Iteration D (done): the Lobby is a big window (`ScrubbleSceneBuilder.Lobby.cs`, `UI/Match/LobbyPanel`): left the players with ready marks plus Settings / Leave / Hide, right the join code (host), address list, the rules as kit rows (`SettingStepper` now wraps a `StepperControl`; sabotage / camera view / map are steppers with `MatchController.SetSabotageMode/SetViewMode/SetMap`; chat filter and custom-words-only are switches; guests see the rules read-only), Customize and Ready / Start. It opens when the lobby phase starts (`PhasePanel.OnShown/OnHiding`); Esc or Hide closes it so players can walk around and an "Open lobby (L)" button, the L key or D-pad down opens it again. The lobby overlays are drawn above the top bar (Game.cs moves the top bar below them) and its dim is opaque. Word choice and the results / game over banner got the kit look but stay compact. NEXT: the in-game HUD (top bar, players, chat, toolbar, item bar) gets its own later pass. NOTE `Place(rect, min, max, left, BOTTOM, right, TOP)`: bottom comes before top. Synthetic key events did not reach the game in one editor session (editor reported unfocused); button-driven checks were used then. `WindowTests` check that the scenes are fully wired.
- **Settings screen** (iterations A and B of the UI cleanup the user asked for are done). Graphics quality (B): `Core/Settings/GraphicsPresets`
  (pure: presets Low/Medium/High/Custom, shadow profiles, MSAA mapping, brightness curve; `GraphicsPresetTests`), `World/Graphics/GraphicsSettingsApplier` (persistent root; sets the active URP asset's shadow resolution/distance/cascades,
  MSAA, render scale, FXAA on cameras, and a `Brightness Volume` with a LiftGammaGain gamma override; restores the pipeline asset in the editor on exit). Defaults = High = what the project had. Soft shadows cannot be toggled at runtime
  (internal setter) so shadow quality is size, distance and cascades only. The old Graphics quality stepper (Mobile/PC levels) is gone: a saved Mobile (0) becomes the Low preset on load. Presets do not touch post-processing or SSAO:
  the user chose that Low keeps the effects. The screen: `UI/Settings/SettingsPanel` (same class name as the old panel, so `PauseMenu` and the menu keep working), pure rules in
  `Core/Settings/SettingsPages` (page stepping, per-page reset, Max FPS slider = limit + Unlimited; `SettingsScreenTests`), controls `StepperControl`/`SwitchControl`/`BarSlider`/`ListPickerControl` (+ one `ListPickerPopup` per screen, own `FocusRoot` priority 32; resolution and language)/`GlowButton`/`PageListButton`,
  `SettingFocus` (help line + scroll into view), colours/sizes in `Config/SettingsStyle`, builders `ScrubbleSceneBuilder.Settings.cs` + reusable `.UiKit.cs` (`KitText/KitButton/KitRow/KitStepper/KitListPicker/KitPickerPopup/KitSwitch/KitBarSlider/KitScrollPage`).
  The GameObject names `Settings Panel` > `Dim` are relied on by the menu's `TitleScreenDirector`. In the Menu scene the home canvas is hidden while it is open (`hideWhileOpen`); `CursorController`
  leaves Esc to it (`SettingsPanel.IsOpen/ClosedThisFrame`). Closing the screen SAVES `player-settings.json`: tests that drive it change the real saved settings of whoever runs the editor.
- **Controls list** (Settings > Controls, under the sliders; read-only, no rebinding yet - the user chose that): `UI/Settings/ControlsGuide` (pure: the rows in `Rows`, `KeyName(bindingPath)`, `Unlisted` actions) and `ControlsListView` (reads the bindings of `Input/Scrubble.inputactions` at runtime, draws key caps: keyboard and mouse in dark caps, gamepad in amber caps, rebuilt on language change). Built by `AddControlsList` in `ScrubbleSceneBuilder.Settings.cs` (inactive templates). WHEN YOU ADD AN INPUT ACTION: add a row to `ControlsGuide.Rows` (or `Unlisted`) and its German label; `ControlsGuideTests` fail otherwise. The menu keys that code handles by hand (Q/E, Esc/B, L) are fixed rows. If rebinding is ever added, the list already reads effective bindings only through `action.bindings` - switch it to `effectivePath`.
- Input is read through `InputScramble` (move/look/drawing pointer) so the potion can reverse it.
- **Drawing input**: the Input System merges consecutive mouse moves into ONE position per frame by default (`InputSettings.disableRedundantEventsMerging`), so a fast stroke had one point per frame. `DrawingInputController` switches merging off while the local player is the drawer (restored afterwards), collects every position from the Draw point action's `performed` callback while the left button is down and feeds them in order (`FastStrokeTests`). An attempt that hooked `InputSystem.onEvent` for this coincided with injected mouse events no longer reaching the actions in the editor (cause not isolated), so the action callback is used instead.

## 6. Maps

`MapRoot` + `MapDefinition` per map in `Config/MapCatalog`; `MapLoader` instantiates the prefab at runtime. **The prefabs `Theater`, `Hangar`, `Ship` and `Village` are the source of truth:
Build Scenes does NOT regenerate them** (the user hand-edits them in Unity; one regeneration once threw their edits away). Rebuilding from code is a separate menu item per map
(`Tools > Scrubble > Regenerate ... (discards hand edits)`). Never overwrite these prefabs without asking.
- Theater: 40 x 52 m playhouse, generated code in `Editor/Art/TheaterBuilder*.cs`.
- Hangar: from the Asset Store pack "Sci-Fi Construction Kit Modular" (`Assets/SciFi Warehouse Kit`, git-ignored; local only; needs the pack to regenerate).
- Ship: from the "Colonial Ship" pack (`Assets/Nokobot`, git-ignored), scaled 1.2x, screen on the aft main sail, `Scrubble/Water` shader sea that follows the camera plus a procedural skybox,
  players who fall below the bounds floor sink for about a second then respawn on the deck (host `AvatarBoundsGuard`). `Art/ShipHull.cs` adds the missing colliders (knee-high curb round the deck,
  solid barrels, invisible ramps replacing the unclimbable stairs); `Tools > Scrubble > Fix Ship Colliders (keeps hand edits)` redoes them on the existing prefab.
- Village Green: from the "RPG Poly Pack - Lite" (`Assets/RPGPP_LT`, git-ignored, local only). 40 x 52 m open meadow, 4 m picket fence ring (pack `fence_wood_02a/c` stretched; 02b has a missing plank so it is skipped; `Art/VillageFence.cs`, menu `Rebuild Village Fence (keeps hand edits)` replaces only the Fence group + hill sizes) + invisible 5 m walls on the fence line, hills scaled up so they show over it, canvas (13.33 x 10 m, centre y 6.8, z 23.9) on a generated round-timber frame between two pack houses at the north end, drawing podium at z 8.9, spawn area 20 x 10 m at (0, -10), winners' podium at z 20.5 facing the audience. The pack has NO colliders: `VillageBuilder` adds box/trunk colliders (`AddBox`, `AddTrunk`). The ground is one vertex-painted mesh (dirt road included; the pack's terrain/path tiles are blobs that sink below a flat ground). Generator: `Editor/Art/VillageBuilder*.cs`, `RpgKit.cs` (URP material conversion), `ScrubbleSceneBuilder.Village.cs` (menu `Regenerate Village Map (discards hand edits)`, only builds when `Village.prefab` is missing). Tests: `VillageMapTests` (fence encloses, spawn free, screen faces podium).
- Winners' podium (all maps): `Winners Podium` group (3 blocks + colliders, inactive in the prefab) referenced by `MapRoot.winnersPodium`; `StageCeremony` switches it on at game over and off in the lobby
  and moves anyone standing there back to the audience. 3 m wide, 1.4/1.0/0.7 m. Ship: on the raised forecastle at the bow (z -23, y 1.8; the bow points to -Z), camera on the main deck.
  `Tools > Scrubble > Resize Winners Podiums (keeps hand edits)` (`Editor/Art/WinnersPodiums.cs`, Site table per map) rebuilds only the podium parts and the ceremony camera; the map builders call it too.
  The old hold-F / LT "look at the screen" camera feature was REMOVED on purpose (the user says it cheats the sabotages): do not bring it back.
- `Tools > Cartoonify Map` (`Editor/Art/Cartoonify*.cs`, `CartoonMaterials.cs`, `TextureAverage.cs`, `WarmAmbient.cs`; tests in `CartoonifyTests`): restyles the OPEN prefab (Prefab Mode) or scene.
  Clones URP Lit / Simple Lit materials into `Assets/_Project/Stylized_Materials` (never edits the pack's), solid base colour = texture average x tint, saturation x1.25 and brightness +15 % towards white,
  grit maps removed, metallic and smoothness 0.15, renderers repointed with Undo. Cutout/transparent keep their base map. It edits the hand-made map prefabs when run in Prefab Mode (it asks first and
  nothing is saved until the user saves), so never run it on them yourself. **The user has run it on the Hangar and Ship and wants them to stay that way** (their materials are the flat clones in `Stylized_Materials`, committed): `Regenerate Hangar Map` / the ship equivalents would discard it, so do not run those without asking. Its ambient button also writes `MapRoot`'s ambient colours; a map with a skybox ignores them in play.
- The user imports other Asset Store packs into `Assets/` (Character_Cactus, Free Burrow Cute Series, GhostCharacter_Free, RPG Monster DUO, RPGPP_LT, Stylized3DMonster, Stylized_Astronaut,
  StylizedFlasks, Syringe_With_Water...). They are untracked on purpose: **never `git add` them** (an accidental `git add -A` once committed 410 pack files and had to be undone).
  Track project folders explicitly. Pack credits go in `Art/ASSET-LICENSES.md`.

## 7. Tooling and workflow that works

Run everything from `D:\Scrubble_Game\ScrubbleWithFriends`. Use forward slashes in the bash tool. A Unity Editor is usually open; drive it with the Unity CLI (`unity command ...`):
- Compile: `unity command script recompile`, then poll `unity command script recompile_status` (check `errors`). A compile error in the test assembly silently skips tests, so always check it.
- Tests: `unity command test run --mode EditMode` (result JSON has Summary and per-test Results).
- Run C# in the editor: `unity command script eval '<code>'` or `unity command script eval_file --file <path.cs>` (code is a method body, `return` a string). Handy for menu items:
  `UnityEditor.EditorApplication.ExecuteMenuItem("Tools/Scrubble/Build Scenes")`.
- Play mode: `unity command editor.playmode start` / `stop`. Open the Bootstrap scene first (`EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity")`), enter Play, then host with an eval:
  `SessionServices.Instance.Identity.SetDisplayName("Host"); SessionServices.Instance.Session.Host()`.
- Console: `unity command console get` / `clear`. Build: `unity command build run --confirm true --outputPath "D:/Scrubble_Game/ScrubbleWithFriends/Builds/Phase<N>/ScrubbleWithFriends.exe"`,
  poll `unity command build status`. The build fails if the Editor is in Play Mode. Sanity check: `UnityPlayer.dll` md5 should equal the earlier good builds
  (`ad83eccc683708dd7fdf9813126dfd1c`); a build interrupted by Unity's "Scene Backup" dialog is corrupt. The first build after new shaders can take 15-25 minutes.
- **After the editor has been in Play Mode, `Build Scenes` fails with a NullReferenceException in `BuildNetworkManagerPrefab` and silently leaves scenes stale** (NGO clears its Reset hook).
  Force a domain reload first (`script recompile` or `EditorUtility.RequestScriptReload()`), run Build Scenes, then confirm the console says "Built Bootstrap, Menu and Game scenes."
- Test with fake players in one editor: get the private `machine` field of `MatchController` by reflection, `machine.AddPlayer(new PlayerId(99))`, `SetReady`, `c.StartMatch()`,
  `machine.TryChooseWord(machine.Drawer, 0)`, `machine.SubmitGuess(...)`; swap the drawer with `typeof(MatchStateMachine).GetProperty("Drawer").SetValue(...)` to make the host a guesser.
  Pickups/hits can be driven through `SabotageController.Referee` (`TryPickUp`, `TryThrow`, `ResolveHit/ResolveBlast`). Fake players have no avatar, so blasts only reach the host's own avatar.
  Screenshots of the editor window: a small PowerShell `PrintWindow` capture of the Unity process works (the `mcp__Claude_Browser` tools do not see the editor).
- Real multi-client tests: Development builds join with `-join <code> -ready -name X`; dev flags `-perflog` and `-autostart` exist (see README).
- Gotchas: `Mathf.SmoothStep(a,b,t)` is a lerp, not GLSL smoothstep. `Theater`/`Hangar`/`Ship` hand edits (section 6). Unity rewrites `ProjectSettings/UnityConnectSettings.asset`,
  `ProjectSettings/ScriptableBuildPipeline.json` and `Assets/AddressableAssetsData/AddressableAssetSettings.asset` on its own: revert them (`git checkout -- <files>`) before committing.
  Source files in this repo mix line endings; edit with exact-match replacements and avoid rewriting whole files. `ChatView`, `UiTheme` etc. read from assets that Unity may hold
  in memory: if an asset value edited on disk is not picked up, reimport it.
- Git: stage explicit paths only (never `git add -A`); commit locally per iteration; the branch for all recent work is `phase-6.5c`.

## 8. Steam phase (Phase 7), when the user starts it

Plan agreed earlier: Steamworks.NET behind the existing abstractions (`INetworkSession`, identity provider, join code). Use test App ID 480 until the user has a real app. Ask the question
batch first (name, App ID, invites vs lobby list, Steam Deck, achievements later), then plan, then build. Do not add any Steam dependency before that. The game stays updatable through SteamPipe
builds; keep a version check on join.

## 9. Memory notes

The assistant's per-user memory (`~/.claude/projects/D--Scrubble-Game/memory/`) holds shorter versions of sections 2, 3 and 6 plus the iteration-delivery routine. This file is the portable copy:
update it when decisions change.
