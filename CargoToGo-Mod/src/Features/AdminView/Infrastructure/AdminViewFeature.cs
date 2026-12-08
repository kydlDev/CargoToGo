// AdminViewFeature.cs - the admin-only "Player cargos" view as a feature of the FeatureRegistry, and its gate.

using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Features.AdminView.Infrastructure;

/// <summary>
///     The admin view (user 2026-12-08). Gate: [General] Enable Mod. While running, the plugin's tick adds the F6 tab
///     for the host / admins (PlayerCargosPage.Tick); stopping removes it. Answering other admins' requests also needs
///     the mod on (AdminViewRules.MayAnswer).
/// </summary>
internal sealed class AdminViewFeature : IFeature
{
    internal const string FeatureId = "admin-view";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewFeature.IsEnabled", RuleLog.StatusSeconds,
                $"AdminViewFeature.IsEnabled: {enabled} (Enable Mod {ModSettings.On})");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("AdminViewFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        bool gone = PlayerCargosPage.Remove();
        ModLog.Verbose("AdminViewFeature: stopped (running " + Running + ", tab gone " + gone + ")");
        return !Running;
    }
}
