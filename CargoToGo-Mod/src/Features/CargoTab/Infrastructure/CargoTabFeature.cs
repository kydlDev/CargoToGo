// CargoTabFeature.cs - the Cargos tab feature of the build menu and its gate.

using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Features.CargoTab.Infrastructure;

/// <summary>
///     The 5th Cargos tab of the build menu. Gate: [General] Enable Mod and [CargoTab] Enable. The tab is built when
///     the build menu is created, so a change needs a game restart (as the setting says).
/// </summary>
internal sealed class CargoTabFeature : IFeature
{
    internal const string FeatureId = "cargo-tab";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On && ModSettings.ShowCargoTab.Value;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoTabFeature.IsEnabled", RuleLog.StatusSeconds,
                $"CargoTabFeature.IsEnabled: {enabled} (Enable Mod {ModSettings.On})");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("CargoTabFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("CargoTabFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
