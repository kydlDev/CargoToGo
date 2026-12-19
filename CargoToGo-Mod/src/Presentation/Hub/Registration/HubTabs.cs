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
        KyConfigText.RegisterTabs("Settings"); // the tab title is translatable through English.json (1.3.0)
        KyTab tab = KyHub.AddTab(CargoToGoPlugin.ModGuid, SettingsId, "Settings", () => KyHub.ConfigEntries(config));
        ModLog.Verbose("HubTabs: settings tab " + (tab != null ? "registered" : "FAILED"));
        return tab != null;
    }

    internal static bool UnregisterModPage()
    {
        if (RuleLog.IsOn())
        {
            const string removing = "removing tab";
            ModLog.Verbose($"HubTabs.UnregisterModPage: {removing} {SettingsId} of {CargoToGoPlugin.ModGuid}");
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
