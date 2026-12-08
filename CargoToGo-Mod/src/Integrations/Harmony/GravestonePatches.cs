// GravestonePatches.cs - Harmony patches that move cargos to the gravestone and back.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CargoToGo.Core;
using CargoToGo.Features.Gravestone.Infrastructure;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: the gravestone hooks of feature Gravestone; the state and decisions are in GravestoneTracker (why:
// see the comment there).

/// <summary>
///     Restoring saved items is not a player action. The game has two Inventory.Load overloads; both are covered
///     (looked up by name so a changed signature in a future game version does not silently break the patch).
/// </summary>
[HarmonyPatch]
internal static class Inv_Load_Allow
{
    internal static IEnumerable<MethodBase> TargetMethods()
    {
        var found = AccessTools.GetDeclaredMethods(typeof(Inventory)).Where(m => m.Name == "Load").Cast<MethodBase>()
            .ToList();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Inv_Load_Allow.TargetMethods: {found.Count} Inventory.Load method(s)");
        }

        return found;
    }

    internal static bool Prepare()
    {
        int n = TargetMethods().Count();
        if (n > 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("Inv_Load_Allow.Prepare: " + n + " Inventory.Load method(s) found, patching");
            }

            return true;
        }

        ModLog.Error("Inventory.Load not found (" + n +
                     " methods): cargos inside a gravestone can be lost when the gravestone reloads. Game version " +
                     "incompatible?");
        return false;
    }

    internal static void Prefix(out bool __state)
    {
        Rules.AllowDepth++;
        __state = true;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Gravestone.AllowPrefix", RuleLog.StatusSeconds,
                $"Gravestone prefix: cargo moves allowed, depth {Rules.AllowDepth}");
        }
    }

    // Finalizer, not Postfix: runs even if Load throws, so the rule can never stay switched off.
    internal static void Finalizer(bool __state)
    {
        if (__state)
        {
            Rules.AllowDepth--;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("Gravestone.AllowFinalizer", RuleLog.StatusSeconds,
                $"Gravestone finalizer: state {__state}, allow depth back to {Rules.AllowDepth}");
        }
    }
}

/// <summary>
///     Building the gravestone is the game's doing as well. Vanilla moves the items without AddItem, but anything that
///     replaces that step (another mod) is covered too. Also writes one log line per death that involved cargos.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.CreateTombStone))]
internal static class Player_CreateTombStone
{
    internal static void Prefix(Player __instance, out bool __state)
    {
        __state = GravestoneTracker.Begin(__instance);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Gravestone.DeathPrefix", RuleLog.StatusSeconds,
                $"Gravestone death prefix: player {__instance?.GetPlayerName()}, tracking {__state}");
        }
    }

    internal static void Finalizer(Player __instance, bool __state)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Gravestone.DeathFinalizer", RuleLog.StatusSeconds,
                $"Gravestone death finalizer: player {__instance?.GetPlayerName()}, tracking {__state}");
        }

        GravestoneTracker.End(__instance, __state);
    }
}

/// <summary>
///     Called at the end of CreateTombStone, after the items were moved: tells the tracker what the gravestone holds.
/// </summary>
[HarmonyPatch(typeof(TombStone), nameof(TombStone.Setup))]
internal static class TombStone_Setup
{
    internal static void Postfix(TombStone __instance)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Gravestone.SetupPostfix", RuleLog.StatusSeconds,
                $"TombStone.Setup postfix: gravestone {__instance?.name} set up");
        }

        GravestoneTracker.SetupDone(__instance);
    }
}
