# Fast Boot

Repo público `caay2000/CSII-fast-boot`. Uso en `README.md`, historial en `CHANGELOG.md`.

## Qué se ha hecho y por qué

- El arranque llegaba a ~50 min. `GameManager.LoadPrefabs` espera 8 fotogramas cada 42 prefabs, y un mod puede
  parchearlo (Harmony) porque los mods cargan justo antes.
- Modos Off, Measure y Fast; traza del arranque e informe de disco de solo lectura.
- 0.1.6 quitó el tiempo por pack: añadía ~15 s y no ayudaba a decidir.
- Conclusión: las fases grandes restantes (base de Paradox Mods, playset, precarga de mods) ocurren antes de que
  cargue cualquier mod. La palanca sin código es quitar packs (`../CSII-asset-usage/`).
- 2026-12-22: con FasterStartup (mod de terceros) el arranque bajó de 12,5 a 8 min (una sola medición).

## Estado

- Mod interno, sin publicar en Paradox Mods.
