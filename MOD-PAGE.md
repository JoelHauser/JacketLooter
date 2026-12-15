<!--
  The mod-page description. Paste everything below this comment into the listing.

  This is not the README: the README is for the repository, this is for someone deciding
  whether to download. When a release changes what a player sees, update both.

  The Forge shows the word "Tarkov" as "T*****", so say "EFT".

  Short-description field:
    "Open one jacket and loot every jacket hanging next to it from one window."
-->

# Jacket Looter

Open one jacket and loot every jacket hanging next to it from one window.

Jackets on the maps often hang in pairs. No more open, search, close, next jacket. Open either one
and both show up side by side, and they get searched one after another.

![Jacket Looter](https://raw.githubusercontent.com/JoelHauser/JacketLooter/main/images/jacket-looter.png)

## What it does

- Every jacket hanging next to the one you opened, in one loot window, each with its own grid
- Shown left to right in the order they hang on the wall
- Searches them one by one at normal speed, using your Search and Attention skills
- Each jacket shows its state: not searched, searching, empty, or how many items it holds
- The SEARCHING bar stays up until every jacket is done; X stops it, SEARCH carries on
- Close the window and come back later: it picks up where it left off
- A jacket hanging on its own opens exactly as in vanilla
- Jackets on the other side of a wall are never included

## What it doesn't do

- It doesn't change the loot. Nothing is rerolled, duplicated, deleted or moved to you
  automatically.
- It doesn't skip searching. Items still turn up one by one.

## Install

Unzip over your SPT folder. Client only, no server part. Settings are in the F12 menu.

For SPT 4.1.x.

## Good to know

- Works alongside [Cabinet Looter](https://github.com/JoelHauser/CabinetSearch), which does the
  same for filing cabinets.
- How far apart jackets may hang and still be looted together is a setting (1.25 m by default,
  which catches every pair on the maps).
- Fika: not tested yet.
