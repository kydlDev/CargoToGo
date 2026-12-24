# CargoToGo

Pack the materials of any build piece into a single **cargo** item, carry it in your inventory and build with it later. One compact item instead of stacks of wood, stone and nails.

## How it works

| What | How |
|---|---|
| **Pack** | Choose a piece in the hammer menu, then **Ctrl + Alt + Left click**, in the menu or in the world |
| **Build** | Place the piece as usual. A matching cargo is used up instead of materials |
| **Repack** | **Alt + Destroy** on a piece that was built from a cargo gives the cargo back |
| **Unpack** | **Ctrl + Alt + Right click** the cargo in your inventory returns the materials |

- Materials come from chests, carts and ships within 20 m first, then from your inventory. **AzuCraftyBoxes** is supported.
- Cargos of the same piece stack up to 10 and weigh as much as what is inside.
- A cargo stays in your inventory: you cannot drop it or put it in a chest. When you die it waits in your gravestone.
- It goes through a portal only if everything inside could.
- You still need the crafting station when you place the piece.
- The build menu gets a **Cargos** tab, and admins see every player's cargos in F6 under **Player cargos**.
- Gamepad: hold LT + LB and press X to pack and unpack, or Y in place of Alt to repack.

## Settings
Press **F6** and pick CargoToGo, or edit `BepInEx/config/com.kydldev.CargoToGo.cfg`.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Off: no packing. Cargos you carry stay safe and can still be unpacked |
| Enable Containers | true | Pack from nearby chests |
| Range | 20 | Search radius in metres; 0 turns the search off |
| ContainersFirst | true | Chests before your inventory |
| IncludeCartsAndShips, UseAzuCraftyBoxes | true | Other places to take materials from |
| Enable Pack In World, Enable Repack | true | The click in the world, and Alt + Destroy |
| AnyPiece | false | Alt + Destroy gives a cargo for every piece, not only for those built from one |
| Enable Effects, Enable Key Hints | true | Dust and sounds, and the hints in build mode |
| Enable Cargo Tab, Cargo stack size, Weight multiplier | true, 10, 1 | Need a game restart |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Only you need it, together with KydlCore, on any server. If the server has it too, both need the same version. The Player cargos tab lists only players who have the mod.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
