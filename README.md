# CSII Fast Boot

A Cities: Skylines II code mod that measures, and can shorten, the prefab loading phase of the game's startup.

The game loads prefabs in `GameManager.LoadPrefabs`: 42 prefabs, then it waits 8 frames, until every prefab asset is
loaded. With ~96,000 prefab assets that is ~2,300 waits and ~18,000 idle frames. Code mods load just before this phase
(`InitializeModManager` runs before `LoadPrefabs`), so a Harmony prefix can replace it. The earlier startup phases
(asset cache, Preload Mods, localization) run before any mod and cannot be changed by a mod.

Status: internal, not published.

## Modes

Options → Fast Boot → Mode. Changes take effect at the next start.

- **Off**: the mod does not patch anything.
- **Measure** (default): the same pace as the game (42 prefabs, then 8 frames), and the log says how long loading,
  adding and waiting took, the frame time while waiting, and the 30 slowest packs to load.
- **Fast**: loads prefabs for a set time per frame (25 to 500 ms, 100 by default) and then waits one frame. Same
  prefabs, same order; only the waits change.

The log is `Logs/FastBoot.log`. A `[progress]` line is written every 10%. The game's `SceneFlow.log` still gets its
`Loaded N prefabs in X s` line, tagged with the mode.

## Boot trace and disk report

In Measure and Fast modes the log also says what happens between the prefab loading and the end of the boot
(`[boot]` and `[frames]` lines), and after the boot a background thread writes a disk report of LocalLow: folder
sizes, cached mods by playset status and old versions, and duplicated large files. Tables in `ModsData/FastBoot/`:
`disk-folders.tsv`, `disk-mods.tsv` (with DLL counts) and `disk-duplicates.tsv`. It only reads; it never deletes anything.

Every mode also writes `ModsData/FastBoot/prefab-packs.tsv`: for each pack, the time to load its prefabs and to add
them to the game. Pack ids (`pdx:<id>`, `local:<name>`, `game`) are the ones Asset Usage uses.

## Build

- Tests: `dotnet test FastBoot.Tests`
- Deploy (game closed): `dotnet build FastBoot -c Release -p:Deploy=true` copies `FastBoot.dll` and `0Harmony.dll`
  (Lib.Harmony 2.2.2, the version 43 installed mods ship) to `Mods/fast-boot`.
