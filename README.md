# ARC ETS2 Auto Drive: ETS2LA source with ARC changes

**ETS2 Auto Drive is based on [ETS2LA](https://ets2la.com) ([GitHub](https://github.com/ETS2LA/ETS2LA)), a free and open-source project.**
ARC Studio builds its own driving features, Turkish interface and support on top of it and ships them in ARC APP.

This repository contains the source code of ARC's changes to the ETS2LA application (core and interface) and to ETS2LA's
open-source projects. It is licensed under the **GNU General Public License v3** (see `LICENSE.txt`), the same license as
ETS2LA, and it comes with **no warranty**. Base version: ETS2LA `v2026.11.5309`. ARC changes up to 2026-12-06.

Translations supported by the ETS2LA translation team. Thank you to the ETS2LA developers, contributors and translators.

## Contents

| Folder | What it is |
|---|---|
| `kaynak/ETS2LA/` | ETS2LA application source tree with ARC's changes (core projects, translations, TruckLib). |
| `kaynak/arayuz/` | `ETS2LA.UI` as ARC ships it: Turkish interface, ARC hub, Open Source page and ETS2LA attribution. |
| `kaynak/ets2la_plugin/` | ETS2LA game SDK plugin (C++, from [ETS2LA/plugin](https://github.com/ETS2LA/plugin), MIT license in its `LICENSE.md`) with ARC's changes. The `fmt` submodule and the SCS SDK come from the upstream repository. |
| `kaynak/arc/ARC.HaritaBudama/` | Map pruning helper used by `ETS2LA.Game` (removes unconnected map nodes to save memory). |
| `kaynak/arc/il_yama/` | Mono.Cecil tool ARC uses to patch some shipped core DLLs; each operation is described in its source. |
| `kaynak/arc/arac/ArcAracAyar.cs` | Truck / bus mode settings shared by the interface. |
| `derlenmis_cekirdek/` | Decompiled source (ILSpy) of every `ETS2LA*.dll` in the Auto Drive release this repository accompanies. |

`derlenmis_cekirdek/` exists because some shipped core DLLs were patched with `il_yama` or built from an older working copy, and
do not match `kaynak/ETS2LA/` line for line. When the two differ, `derlenmis_cekirdek/` shows what is actually shipped. It also
holds parts that `kaynak/ETS2LA/` does not have: the embedded resources (such as the extractor's `DeepStartPaths` data) and
`ETS2LA.Backend`'s ARC license check (`ArcLisans`). Two edits were made to it: the build machine's user folder in source-file path
strings (`C:\Users\dev\...`) and the license server key (`<ANAHTAR>`).

## Not included

These ship with ETS2 Auto Drive but are closed source, are not covered by this repository's GPLv3 license, and their source is
not published:

- ETS2LA's closed-source plugins and libraries: Pathfinding, Lane Assist, Adaptive Cruise Control, PathLib and PIDLib.
  ARC distributes them with its changes with the permission of the ETS2LA developer.
- ARC's own plugins: ARC.DriveAssist, ARC.CabinLight (with arclight), ARC.RoadArrows and ARC.Discord.
- RealForceFeedback (by zkhan4509).

## Notes

This repository provides source code only: no prebuilt binaries and no build instructions.

- ARC changes the Windows version-info strings of the shipped `ETS2LA*.dll` files from `ETS2LA` to `ARCAPP` (no code
  change), and adds `ARC.HaritaBudama.dll` to `ETS2LA.deps.json` so .NET loads it.
- The license server key in this source is replaced with a placeholder (`<ANAHTAR>`).

---

## Türkçe

**ETS2 Auto Drive, ücretsiz ve açık kaynaklı [ETS2LA](https://ets2la.com) projesini temel alır.** Bu depo, ARC'ın ETS2LA
uygulaması (çekirdek ve arayüz) ve ETS2LA'nın açık kaynak projeleri üzerinde yaptığı değişikliklerin kaynak kodudur; GPLv3
lisanslıdır ve hiçbir garanti verilmez. ETS2LA'nın kapalı kaynak eklentileri (geliştiricisinin izniyle ARC değişiklikleriyle
dağıtılır), ARC'ın kendi eklentileri ve RealForceFeedback kapalı kaynaktır ve bu depoda yoktur.
