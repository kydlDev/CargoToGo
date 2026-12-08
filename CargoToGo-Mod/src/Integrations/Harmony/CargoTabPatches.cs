// CargoTabPatches.cs - Harmony patches that add the Cargos tab to the build menu.

using System;
using CargoToGo.Core;
using CargoToGo.Features.CargoTab.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: the hammer menu hooks of feature CargoTab; the work is CargoTab.Install / CargoTab.Tick.
// ---------------------------------------------------------------- hooks
[HarmonyPatch(typeof(BuildUi), "Awake")]
internal static class BuildUi_Awake
{
    internal static void Postfix(BuildUi __instance)
    {
        try
        {
            CargoTab.Install(__instance);
        }
        catch (Exception e)
        {
            ModLog.Error("Adding the Cargos tab failed; the build menu keeps its 4 vanilla tabs | " + e);
        }
    }
}

[HarmonyPatch(typeof(BuildUi), "Update")]
internal static class BuildUi_Update
{
    internal static void Postfix(BuildUi __instance)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BuildUi_Update.Postfix", RuleLog.StatusSeconds,
                $"BuildUi.Update postfix: Cargos tab tick (build menu {__instance?.name})");
        }

        CargoTab.Tick(__instance);
    }
}
