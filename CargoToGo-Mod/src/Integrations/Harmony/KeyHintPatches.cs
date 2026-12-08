// KeyHintPatches.cs - Harmony patches that show the Pack cargo / Repack key hints.

using CargoToGo.Core;
using CargoToGo.Features.KeyHints.Infrastructure;
using HarmonyLib;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: every Harmony patch lives in src/Integrations/Harmony. Build-mode key hint bar (feature KeyHints:
// [KeyHints] Enable). ---------------------------------------------------------------- build-mode key hint bar
[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
internal static class KeyHints_UpdateHints
{
    internal static void Postfix(KeyHints __instance)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyHints.Postfix", RuleLog.StatusSeconds,
                $"KeyHints postfix: key hint tick (hints {__instance?.name})");
        }

        KeyHintUi.Tick(__instance);
    }
}
