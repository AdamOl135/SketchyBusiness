# Agent instructions for Scrubble With Friends

Read [CLAUDE.md](CLAUDE.md) and [README.md](README.md) first for the full architecture, standing rules, map rules, and Unity workflow.

## Mandatory delivery routine for every new implementation

After every new feature or gameplay implementation (not just major phases), finish with a playable Windows build and a clean zip:

1. Recompile with 0 errors and run the EditMode test suite (`unity command test run --mode editor` or `unity test . --mode EditMode`).
2. Build a new Windows player into `Builds/Phase<N>/ScrubbleWithFriends.exe`, incrementing `<N>` past the latest `Phase<N>` folder in `Builds/`.
3. Sanity-check the build: confirm `ScrubbleWithFriends.exe` exists and `UnityPlayer.dll` MD5 matches earlier good builds (`ad83eccc683708dd7fdf9813126dfd1c`).
4. Zip the contents of `Builds/Phase<N>/` directly at the zip root (no wrapping `Phase<N>/` folder) to `Builds/ScrubbleWithFriends-<N>.zip`.
5. Delete all older `Builds/ScrubbleWithFriends-*.zip` files so only the newest zip stays in `Builds/`.
6. Never commit or push `Builds/` (it is git-ignored) and never `git add` untracked Asset Store packs (`Assets/Character_Cactus`, `Assets/RPGPP_LT`, `Assets/Nokobot`, `Assets/SciFi Warehouse Kit`, etc.).
7. Revert Unity auto-touched noise files (`ProjectSettings/UnityConnectSettings.asset`, `ProjectSettings/ScriptableBuildPipeline.json`, `Assets/AddressableAssetsData/AddressableAssetSettings.asset`) if unchanged by your work, commit explicitly staged project files locally on `phase-6.5c`, and push only when the user asks.
