// RepackFeature.cs - the repack feature (Alt + destroy turns a piece back into a cargo) and its gate.

using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Features.Repack.Infrastructure;

/// <summary>ALT + destroy turns a piece back into a cargo. Gate: [General] Enable Mod and [Repack] Enable.</summary>
internal sealed class RepackFeature : IFeature
{
    internal const string FeatureId = "repack";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On && ModSettings.Repack.Value;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RepackFeature.IsEnabled", RuleLog.StatusSeconds,
                $"RepackFeature.IsEnabled: {enabled} (Enable Mod {ModSettings.On})");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("RepackFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("RepackFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
