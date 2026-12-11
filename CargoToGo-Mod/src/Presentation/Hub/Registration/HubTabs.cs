// HubTabs.cs - what CargoToGo declares to the KY hub: its title and settings tab.

using BepInEx.Configuration;
using CargoToGo.Bootstrap;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace CargoToGo.Presentation.Hub.Registration;

/// <summary>
///     What CargoToGo declares to the KY hub (F6, MIGRATION_PLAN B11): its title and its settings tab (every config
///     entry).
/// </summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";

    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(CargoToGoPlugin.ModGuid, "Cargo To Go");
        KyTab tab = KyHub.AddTab(CargoToGoPlugin.ModGuid, SettingsId, "Settings", () => KyHub.ConfigEntries(config));
        ModLog.Verbose("HubTabs: settings tab " + (tab != null ? "registered" : "FAILED"));
        return tab != null;
    }

    internal static bool UnregisterModPage()
    {
        if (RuleLog.IsOn())
        {
#pragma warning disable S4055 // D-030: log text, not player text
            ModLog.Verbose($"HubTabs.UnregisterModPage: removing tab {SettingsId} of {CargoToGoPlugin.ModGuid}");
#pragma warning restore S4055
        }

        KyHub.RemoveTab(CargoToGoPlugin.ModGuid, SettingsId);
        {
            bool unregisterModPage = !KyHub.HasTab(CargoToGoPlugin.ModGuid, SettingsId);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"HubTabs.UnregisterModPage: returns {unregisterModPage} (line 25)");
            }

            return unregisterModPage;
        }
    }
}
