# JacketLooter -- working notes for Claude

Opening a jacket that hangs next to other jackets shows the whole group in one loot panel and
searches them one after another. A jacket hanging alone opens as vanilla. Client only, one BepInEx
plugin, GUID `com.mybutthasarash.jacketlooter`. Built 2026-12-14 from Cabinet Looter 1.0.4
(H:\SPTMods\CabinetLooter): the panel, search chain, headings, Ctrl+click routing, top bar and
heading alignment are that mod's code, renamed. Read its CLAUDE.md for why each piece is the way
it is; every fix there applies here too.

## State

**1.0.0 released 2026-12-14** (v1.0.0 on fa0cd2b, Latest, zip = DLL only; MOD-PAGE.md holds the Forge text, screenshot images/jacket-looter.png). Installs still hold 0.1.0 (same code, logs 0.1.0). 0.1.0 built against H:\SPT4.1.X with no warnings, zip in `dist\`. Pushed to github.com/JoelHauser/JacketLooter main (1c5a3fa), no release. Installed in H:\SPT4.1.X FIKA and H:\SPT4.1.X (beside Cabinet Looter) 2026-12-14 (00CB87D1).
**Confirmed in game 2026-12-14 (H:\SPT4.1.X, Reserve):** Joel saw both jackets of a pair in one
window. LogOutput.log: loaded, no Jacket Looter errors; Cabinet Looter showed a 2-cabinet cluster in
the same raid, so the two coexist. Jacket debug logging was off, so the wall-ray and search-chain
details were not logged; threes, Ctrl+click and tab switch not yet checked.

```
scripts\pack.ps1 -SPTPath H:\SPT4.1.X            # build + zip into dist\
scripts\pack.ps1 -SPTPath H:\SPT4.1.X -Install   # also copy into BepInEx\plugins
```
Run through PowerShell, not Bash. Hot-reload ready (`HotReloadTeardown`, `JacketSession.Reset`).

## What differs from Cabinet Looter

- `Jackets.FindGroup` replaces cabinets + cluster mode: a sphere overlap (radius = setting, default
  1.25 m, centre to centre) around the opened jacket, then around each jacket found, on the opened
  jacket's own layer; a jacket is kept only if a ray between the two centres
  (`HighPolyWithTerrainMask`) hits nothing outside the two jackets' models (`jacket_0N`, the
  lootable's parent). Nearest first, capped by "Most jackets in a group".
- Panel order is left to right as the player sees it (`Camera.main` right vector); the search
  order still starts with the opened jacket. Headings say `JACKET n (OPENED)`.
- No drawer slide: jackets have no door.

## Verified facts (2026-12-14, from files, not game)

- Five jacket container templates in the server's items.json, all 2x2: `578f8778245977358849a9b5`
  Jacket, `5914944186f774189e5e76c2` jacket_key204, `5937ef2b86f77408a47244b3`
  jacket_yellow_quest, `59387ac686f77401442ddd61` jacket_key114_feld,
  `67adf4a95247ac91530fcec7` loot_container_labyrinth_jacket.
- Scenes (UnityPy over every `level*` file, matched on the 256 jacket container ids in the maps'
  staticContainers.json): 286 jackets, each a `LootableContainer` on `jacket_0N_LOOTABLE`,
  layer 22, own BoxCollider ~0.3 x 0.25 x 0.8 m, parent `jacket_0N` (model, 3 mesh siblings).
  Folders above are map organisation, not hangers.
- Groups at 1.25 m: 58 pairs, 4 threes, 158 alone. Grouped jackets hang at the same height
  (dy <= 0.25 m), 0.25-1.2 m apart; nearest-neighbour distances jump from 1.25 m (128) to 3 m (140).

## First raid test

1. `LogOutput.log`: `Jacket Looter 0.1.0 loaded.`
2. F12 -> **Log jacket details** on. Opening a jacket logs `Opened jacket_0N_LOOTABLE ...: N
   jacket(s) in its group` and, for a pair, `Showing 2 jackets, ...`. Unseen so far: whether
   jacket opens pass through `InteractionContextHelper.OnContainerOpen` like drawers, and whether
   the wall ray lets real pairs through (a `Left out ... something is between` line on a pair
   hanging side by side would mean the hooks or wall block it).
3. Panel: jackets side by side in wall order, opened one highlighted, both searched in turn.
4. Ctrl+click from a non-opened jacket goes to the player; tab switch Gear -> Health -> Gear keeps
   the group.
5. Cabinet Looter installed at the same time: both patch the same methods; each only acts on its
   own containers, so they should not interfere. Check one cabinet and one jacket in the same raid.
