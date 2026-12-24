What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Containers**

| Setting | Default | What it does |
|---|---|---|
| Range | 20 | Radius (m) around the player to search for chests when packing a cargo. 0 turns CargoToGo's own search off (combine with UseAzuCraftyBoxes to rely only on AzuCraftyBoxes' range). |
| UseAzuCraftyBoxes | true | If AzuCraftyBoxes is installed, also pack from the containers it reaches: its own Container Range, chest toggles, item include/exclude rules, 'leave one', drawers and bags. Works even when Range is 0. Needs Containers Enable. |
| ContainersFirst | true | Take materials from chests before the player's inventory. |
| IncludeCartsAndShips | true | Also pack from the storage of carts and ships in range. A cart somebody else is pulling is skipped. |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Also write DEBUG lines (blocked actions, tagging, ...) to the BepInEx log. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Master switch. Off = CargoToGo does nothing new (no packing, repacking, key hints or tab); cargos you already carry stay safe and can still be unpacked. |
| Enable Containers | true | Allow packing materials from nearby chests. |
| Cargo stack size | 10 | How many cargos of the same piece share one inventory slot (1 = no stacking). Needs a game restart. |
| Enable Pack In World | true | Ctrl+Alt + left click with a piece selected (in the world) packs a cargo instead of placing the piece. |
| Enable Repack | true | ALT + destroy turns a piece that was built from a cargo back into a cargo. |
| PackPad | LT + LB + X | Gamepad: hold LT + LB + X while you place / destroy, the same as holding Ctrl + Alt (pack a piece into a cargo, unpack a cargo). on a gamepad: hold the first buttons and press the last one (game button names joined with '+', default LT + LB + X). None = no gamepad combo. Controller support has not been tested with a real controller. |
| Enable Effects | true | Play build dust / sound / the piece's break effect when a cargo is packed. |
| Enable Key Hints | true | Show the Pack cargo / Repack shortcuts in the build-mode key hint bar (keyboard only). |
| Enable Cargo Tab | true | Add a 5th "Cargos" tab to the build menu that lists the pieces you currently hold a cargo for. Needs a game restart. |
| Weight multiplier | 1 | Cargo weight = contents weight x this. Needs a game restart. |

**Repack**

| Setting | Default | What it does |
|---|---|---|
| AltPad | LT + LB + Y | Gamepad: hold LT + LB + Y, the same as holding Alt (destroying a piece returns a cargo). on a gamepad: hold the first buttons and press the last one (game button names joined with '+', default LT + LB + Y). None = no gamepad combo. Controller support has not been tested with a real controller. |
| AnyPiece | false | ALT + destroy returns a cargo even for pieces that were not built from a cargo. |
