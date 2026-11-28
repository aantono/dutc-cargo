# DUTC Cargo Bars

![DUTC Cargo Bars](thumb.png)

A **Space Engineers** Programmable Block (PB) in-game script that displays live cargo and gas tank fill levels—plus optional configurable contents and telemetry—on LCDs directly attached to containers and gas tanks.

Inspired by the direct-attachment per-LCD workflow of **[Isy's Cargo Bars](https://steamcommunity.com/sharedfiles/filedetails/?id=1567514205)**, built with the unified **DUTC Screen Kit** sprite visual system from the **[DUTC script family](https://steamcommunity.com/sharedfiles/filedetails/?id=3789969690)**.

---

## Features

- **Exact Direct-Attachment Detection:** Uses `Min..Max` voxel face adjacency via `CubeGrid.GetCubeBlock`, prioritizing mounting faces (`Backward`, `Down`, `Up`) and preferring Cargo Containers / Gas Tanks over generic inventory blocks. Works accurately on any vanilla or modded block size (1×1×1, 3×3×3, 5×5×5+ silos) and self-binds on modded containers with built-in LCDs.
- **Zero-Setup Auto-Discovery + Drop-In Tags:** Fresh/blank LCDs mounted directly onto a Cargo Container or Gas Tank are auto-discovered automatically (`AUTO_ATTACH_UNTAGGED = true`), while skipping `[ignore]`, other DUTC/IIM tags, and panels with manually written text or built-in SE scripts. Also recognizes `[CARGO]`, `[DUTC-BAR]`, and `[Cargobar]` (case-insensitive) for explicit tagging or non-container inventory blocks, plus multi-surface blocks via `[CARGO:1]` or `@1 [CARGO]` in Custom Data.
- **Unified DUTC Screen Kit Visuals:** Dark slate canvas, diagonal hazard stripes, framed progress bars with 25/50/75% tick notches, zebra-striped item lists, and page scrollbars.
  - Teal/Cyan (`#50C8DC`) brand accent, with automatic Hydrogen (`#FF8C3C`) / Oxygen (`#50B4FF`) header tinting (mod-safe via `MyResourceSinkComponent.AcceptedResources`) and DUTC Inventory category tinting (`Ores`, `Ingots`, `Components`, `Tools`, `Ammo`, `Bottles`, `Food`, `Ice`, `Gravel`).
- **3 Responsive Layout Profiles** (automatically selected by LCD aspect ratio):
  - **Strip / Corner LCD** (`aspect >= 2.8`, e.g. `512×86`): Compact 2-row header + full-width DUTC fill bar, optional compact volume/status or top item.
  - **Wide LCD** (`1.5 <= aspect < 2.8`, e.g. `512×256`): Compact header, prominent fill bar + %, 2-column zebra-striped item list (cargo) or 3 telemetry tiles (tanks).
  - **Square / Standard / Transparent / Inset LCD** (`aspect < 1.5`, e.g. `512×512`): Full DUTC Screen Kit card with hero gauge, exact volume & mass, auto-paged item breakdown with category-colored volume bars (cargo) or 2×2 flow rate, ETA & stockpile/refill tiles (gas tanks).
- **PB Diagnostic Screen:** Renders live bound counts, runtime stats, version, and unbound panel diagnostics on the Programmable Block's own screen (`Me.GetSurface(0)`).

---

## Quick Start

1. Load `Script.cs` into a Programmable Block (**Edit** → **Check Code** → **OK**). No timer block is required.
2. Mount any LCD (Corner, Wide, Standard, Transparent, Sci-Fi, or Inset) directly onto a Cargo Container, Gas Tank, or other inventory block.
3. Add `[CARGO]` (or `[DUTC-BAR]` / `[Cargobar]`) to the LCD's name.
   - For multi-surface blocks (Cockpits, Inset LCDs): use `[CARGO:0]`, `[CARGO:1]`, or `@1 [CARGO]` in Custom Data.
4. *(Optional)* Open the LCD's **Custom Data** to customize displayed telemetry, item filters, sorting, layout, or manual `blockName=`.

---

## Per-LCD Custom Data Options

When a tagged LCD has empty Custom Data, the script seeds this template non-destructively (delete any line to inherit the script-top master default):

| Key | Default | Description |
| :--- | :--- | :--- |
| `blockName=` | *(auto)* | Manual target container/tank name override (for remote or ambiguous mounts) |
| `title=` | *(block name)* | Custom display title (otherwise uses target name with `(xx.x%)` stripped) |
| `layout=` | `auto` | Force layout mode: `auto`, `strip`, `wide`, or `card` |
| `uiScale=` | `1.0` | Per-screen UI scale multiplier (`0.3`–`3.0`) |
| `showName=` | `true` | Show target container/tank title |
| `showPercent=` | `true` | Show fill percentage |
| `showExact=` | `true` | Show exact volume (`L` / `kL` / `ML`) |
| `showMass=` | `true` | Show cargo mass (`kg` / `t`) on Wide/Square layouts |
| `showContents=` | `true` | Show item list (cargo) or flow/ETA tiles (tanks) |
| `contentSort=` | `volume` | Cargo item sort order: `volume`, `count`, or `name` |
| `maxItems=` | `0` | Max items displayed (`0` = unlimited, auto-paged) |
| `filter=` | *(all)* | Comma-separated include/exclude terms, e.g. `Ingot,SteelPlate,!Gravel` |
| `showFlow=` | `true` | Show smoothed gas tank fill/drain rate (`L/s` / `kL/s`) and ETA |
| `showTicks=` | `true` | Draw subtle 25% / 50% / 75% tick marks on progress bars |
| `stripExact=` | `true` | Show compact volume/status on Corner/Strip LCDs |
| `stripTopItem=` | `false` | Show top item summary on Corner/Strip LCDs |
| `friendlyNames=` | `true` | Format `SteelPlate` → `Steel Plate`, `Ingot/Stone` → `Gravel` |
| `colorMode=` | `auto` | Bar coloring: `auto`, `cargo`, `fuel`, `brand`, or `category` |
| `reverseColor=` | `false` | Invert cargo/fuel color direction |
| `note=` | *(none)* | Optional custom subtitle/note line |
| `inventory=` | `all` | For multi-inventory blocks (Refineries/Assemblers): `all`, `0`, or `1` |

---

## Programmable Block Arguments

| Argument | Action |
| :--- | :--- |
| `rescan` | Immediately re-scan grid blocks and container bindings |
| `diag` | Toggle detailed per-panel diagnostic output in PB Echo (subtype, layout, surface size, target) |
| `pause` | Pause LCD redraws |
| `resume` | Resume LCD redraws and rescan immediately |
| `reset` | Append any missing default keys to LCD Custom Data without overwriting edits |
| `reset all` | Restore the full default Custom Data template on all tagged LCD panels |

---

## Local Testing & Deployment

Run the local Space Engineers `Bin64` compile-check and 29-test suite (and optionally deploy only `Script.cs` + `thumb.png` to Space Engineers' `IngameScripts\local` folder without `.git` or test files):

```powershell
# Compile-check + run unit tests
powershell -ExecutionPolicy Bypass -File .\deploy.ps1 -TestOnly

# Compile-check + run unit tests + copy Script.cs & thumb.png to SE IngameScripts\local
powershell -ExecutionPolicy Bypass -File .\deploy.ps1
```

---

## Credits

- Behavior & per-LCD workflow inspired by **Isy's Cargo Bars** (`1567514205`)
- Unified sprite UI system & visual language inspired by **Dutchess77's DUTC suite** (`3789969690`, `3789962197`, `3789968698`, `3813959643`)
