# Fast Boot

Public repo `caay2000/CSII-fast-boot`. Usage in `README.md`, history in `CHANGELOG.md`.

## What was done and why

- Startup reached ~50 min. `GameManager.LoadPrefabs` waits 8 frames every 42 prefabs, and a mod can patch it
  (Harmony) because mods load just before.
- Off, Measure and Fast modes; startup trace and a read-only disk report.
- 0.1.6 removed the per-pack timing: it added ~15 s and did not help decide anything.
- Conclusion: the remaining big phases (Paradox Mods base, playset, mod preload) happen before any mod loads.
  The no-code lever is removing packs (`../CSII-asset-usage/`).
- 2026-12-22: with FasterStartup (third-party mod) startup dropped from 12.5 to 8 min (a single measurement).

## Status

- Internal mod, not published on Paradox Mods.
