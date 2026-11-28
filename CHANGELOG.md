# Changelog

## 0.1.5
- Time per pack in every mode (it was Measure only): loading and, new, adding each prefab to the game, so the
  slowest-packs list ranks by both. `ModsData/FastBoot/prefab-packs.tsv` has one row per pack (`pdx:<id>`, `local:<name>`
  or `game`, the same ids Asset Usage uses) with assets, prefabs, `load_ms`, `add_ms` and `total_ms`.
- `disk-mods.tsv` gets `dlls` and `dll_bytes` per cached mod, to estimate what each enabled mod adds to the phases a
  mod cannot time (Preload Mods and the registration of mods run before any mod loads).

## 0.1.4
- Fix: 0.1.3 patched the generic `MenuHelpers.UpdateMeta` for maps and for saves. Both instantiations share one body,
  so Harmony mixed them: the saves list could fail to fill (`ArrayTypeMismatchException` in Player.log) and the timing
  was attributed to the wrong list. Generic methods are no longer patched.
- `[menu]` lines now time `MenuUISystem.UpdateMaps` and `UpdateSaves`, and for the saves list the time it took to reach
  each save (through `FilterSaves`), with the five slowest.

## 0.1.3
- `[menu]` lines: time of each step of `MenuUISystem.OnWorldReady`, the handler that took 234–366 s at boot
  (`MenuHelpers.UpdateMeta` for the maps and saves lists, with the item count, `GetAvailableCloudTargets`,
  `GetAvailableMapFilters`, `UpdateOwnedPrerequisiteBinding`, `UpdateCanContinueBinding`). Only calls of 100 ms or more
  are logged, with the boot phase they ran in.

## 0.1.2
- `onWorldReady`: each handler is named by the type of its target (the actual game or mod system), not by the method's
  declaring type: in 0.1.1 all 1543 handlers showed as `Game.GameSystemBase.WorldReady`, one of them taking 234 s.
- Only handlers of 100 ms or more get their own line, plus one line with the count and total time of the rest; the
  list at the start is grouped by assembly.

## 0.1.1
- Boot trace (modes Measure and Fast): `[boot]` lines with time and frame for prefabs loaded, thumbnails,
  each `onWorldReady` handler with its mod and duration, achievements and the end of the boot; `[frames]` lines every
  10 s with the frame count, the worst frame and the time in frames over 100 ms, until 30 s after the boot.
- Disk report after the boot, in a background thread: size and files of each LocalLow folder, each cached mod with its
  playset status and whether it is an old version beside a newer one, and files of 1 MB or more with the same name and
  size in several places. Summary in `Logs/FastBoot.log`, tables in `ModsData/FastBoot/disk-*.tsv`.

## 0.1.0
- Harmony prefix on `GameManager.LoadPrefabs` with three modes: Off, Measure (game pace, with timings and the slowest
  packs in the log) and Fast (a loading time per frame instead of 8 frames every 42 prefabs).
