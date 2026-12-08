// PackingFeature.cs - the packing feature (Ctrl+Alt + click) and building with a cargo, and its gate.

using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Pack the materials of a piece into a cargo (Ctrl+Alt + click) and build with a cargo. Gate: [General] Enable Mod
///     and [PackInWorld] Enable. The patches (Integrations/Harmony/PackingPatches) check the same settings on every
///     call.
/// </summary>
internal sealed class PackingFeature : IFeature
{
    internal const string FeatureId = "packing";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On && ModSettings.PackInWorld.Value;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackingFeature.IsEnabled", RuleLog.StatusSeconds,
                $"PackingFeature.IsEnabled: {enabled} (Enable Mod {ModSettings.On})");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("PackingFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("PackingFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
