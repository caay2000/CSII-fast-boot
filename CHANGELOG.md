# Changelog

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
