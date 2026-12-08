// CargoRulesPatches.cs - Harmony patches that apply the cargo rules to inventories and containers.

using System;
using System.Linq;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: every Harmony patch lives in src/Integrations/Harmony. A cargo stays in the player's own
// inventory; Ctrl+Alt + right click unpacks it; portal rules (Rules in Features/Packing).
[HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(ItemDrop.ItemData))]
internal static class Inv_Add1
{
    internal static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
    {
        if (!Rules.Blocked(__instance, item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Inv_Add1.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Inv_Add1.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        __result = false;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Inv_Add1.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Inv_Add1.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(ItemDrop.ItemData), typeof(Vector2i))]
internal static class Inv_Add2
{
    internal static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
    {
        if (!Rules.Blocked(__instance, item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Inv_Add2.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Inv_Add2.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        __result = false;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Inv_Add2.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Inv_Add2.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(Inventory), "AddItem", typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int),
    typeof(bool))]
internal static class Inv_Add3
{
    internal static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
    {
        if (!Rules.Blocked(__instance, item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Inv_Add3.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Inv_Add3.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        __result = false;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Inv_Add3.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Inv_Add3.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), typeof(Inventory), typeof(ItemDrop.ItemData))]
internal static class Inv_Move1
{
    internal static bool Prefix(Inventory __instance, ItemDrop.ItemData item)
    {
        if (!Rules.Blocked(__instance, item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Inv_Move1.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Inv_Move1.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        Rules.Warn(Loc.T("cg_cant_leave"));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Inv_Move1.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Inv_Move1.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), typeof(Inventory), typeof(ItemDrop.ItemData),
    typeof(int), typeof(int), typeof(int))]
internal static class Inv_Move2
{
    internal static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
    {
        if (!Rules.Blocked(__instance, item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Inv_Move2.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Inv_Move2.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        Rules.Warn(Loc.T("cg_cant_leave"));
        __result = false;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Inv_Move2.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Inv_Move2.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
internal static class Grid_Drop
{
    internal static bool Prefix(InventoryGrid __instance, ItemDrop.ItemData item, ref bool __result)
    {
        if (!Rules.Blocked(__instance.GetInventory(), item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Grid_Drop.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Grid_Drop.Prefix: item={item?.m_shared?.m_name} allowed (not a cargo leaving its owner)");
            }

            return true;
        }

        Rules.Warn(Loc.T("cg_cant_leave"));
        __result = false;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Grid_Drop.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Grid_Drop.Prefix: item={item?.m_shared?.m_name} vetoed (a cargo stays in its owner's " +
                $"inventory), original skipped");
        }

        return false;
    }
}

[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem))]
internal static class Hum_Drop
{
    internal static bool Prefix(Inventory inventory, ItemDrop.ItemData item, ref bool __result)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Hum_Drop.Prefix", RuleLog.StatusSeconds,
                $"Hum_Drop.Prefix(inventory={inventory}, item={item}, __result={__result})");
        }

        if (!CargoLookup.IsCargo(item))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Hum_Drop.Prefix:40", RuleLog.StatusSeconds,
                    $"Hum_Drop.Prefix: returns true (line 40) - inputs (inventory={inventory}, item={item}, " +
                    $"__result={__result})");
            }

            return true;
        }

        Player me = Player.m_localPlayer;
        bool foreign =
            me != null && inventory != null && inventory != me.GetInventory(); // e.g. dragged out of a gravestone
        // the mod takes over what the player may do with a cargo: the flight recorder keeps where they were and what
        // they carried (PROJECT_RULES 28)
        string veto = foreign ? "foreign drop" : "drop";
        FlightRecorder.Track(me, "cargo carrier",
            () => me != null
                ? "cargos " + me.GetInventory().GetAllItems().Count(CargoLookup.IsCargo) + ", last veto " + veto
                : "player gone");
        Rules.Warn(Loc.T(foreign ? "cg_cant_drop_foreign" : "cg_cant_drop"));
        __result = false;
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Hum_Drop.Prefix:45", RuleLog.StatusSeconds,
                    $"Hum_Drop.Prefix: returns false (line 45) - inputs (inventory={inventory}, item={item}, " +
                    $"__result={__result})");
            }

            return false;
        }
    }
}

[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UseItem))]
internal static class Hum_Use
{
    internal static bool Prefix(ItemDrop.ItemData item)
    {
        if (!CargoLookup.IsCargo(item))
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("Hum_Use.Prefix:allowed", RuleLog.StatusSeconds,
                    $"Hum_Use.Prefix: item={item?.m_shared?.m_name} is not a cargo, use allowed");
            }

            return true;
        }

        Rules.Warn(Loc.T("cg_use_only_build"));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Hum_Use.Prefix:vetoed", RuleLog.StatusSeconds,
                $"Hum_Use.Prefix: cargo {item?.m_shared?.m_name} vetoed (a cargo is used from the build menu only)");
        }

        return false;
    }
}

// ---------------------------------------------------------------- Ctrl+Alt+Right-click destroys a cargo (materials
// come back)
[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
internal static class Gui_RightClick
{
    internal static bool Prefix(InventoryGrid grid, ItemDrop.ItemData item)
    {
        try
        {
            if (!CargoLookup.IsCargo(item) || !Packer.Ctrl || !Packer.Alt)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Gui_RightClick.Prefix:61", RuleLog.StatusSeconds,
                        $"Gui_RightClick.Prefix: returns true (line 61) - inputs (grid={grid}, item={item})");
                }

                return true;
            } // normal path -> UseItem is blocked above

            Player me = Player.m_localPlayer;
            if (me == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Gui_RightClick.Prefix:63", RuleLog.StatusSeconds,
                        $"Gui_RightClick.Prefix: returns false (line 63) - inputs (grid={grid}, item={item})");
                }

                return false;
            }

            if (grid.GetInventory() != me.GetInventory())
            {
                Rules.Warn(Loc.T("cg_unpack_own"));
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("Gui_RightClick.Prefix:64", RuleLog.StatusSeconds,
                            $"Gui_RightClick.Prefix: returns false (line 64) - inputs (grid={grid}, item={item})");
                    }

                    return false;
                }
            }

            CargoUnpacker.Unpack(me, item);
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Gui_RightClick.Prefix:66", RuleLog.StatusSeconds,
                        $"Gui_RightClick.Prefix: returns false (line 66) - inputs (grid={grid}, item={item})");
                }

                return false;
            }
        }
        catch (Exception e)
        {
            ModLog.Error("OnRightClickItem hook failed" + " | " + e);
            return true;
        }
    }
}

// ---------------------------------------------------------------- portal rules Vanilla
// Inventory.IsTeleportable(allowAllItems) already applies everything the world / portal decides: TeleportAll world
// modifier and the portal's own allow-all flag skip the item check, otherwise every item's m_teleportable must be true;
// NoPortals / NoBossPortals are handled in TeleportWorld.Teleport. So we deliberately do NOT override its result. We
// only make sure each cargo's m_teleportable reflects the materials inside it at this moment, so cargos holding ores /
// ingots are blocked exactly like the loose items.
[HarmonyPatch(typeof(Inventory), "IsTeleportable")]
internal static class Inv_IsTeleportable
{
    internal static void Prefix(Inventory __instance)
    {
        try
        {
            foreach (ItemDrop.ItemData it in __instance.GetAllItems())
            {
                if (CargoLookup.IsCargo(it))
                {
                    CargoFactory.RefreshTeleportable(it);
                }
            }
        }
        catch (Exception e)
        {
            ModLog.Error("Inventory.IsTeleportable hook failed" + " | " + e);
        }
    }
}
