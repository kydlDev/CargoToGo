// KeyHintsFeature.cs - the Pack cargo / Repack key hint feature and its gate.

using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Features.KeyHints.Infrastructure;

/// <summary>
///     The Pack cargo / Repack hints in the build-mode key hint bar. Gate: [General] Enable Mod and [KeyHints] Enable.
///     KeyHintUi hides its row on the next tick when the gate closes.
/// </summary>
internal sealed class KeyHintsFeature : IFeature
{
    internal const string FeatureId = "key-hints";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On && ModSettings.ShowKeyHints.Value;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyHintsFeature.IsEnabled", RuleLog.StatusSeconds,
                $"KeyHintsFeature.IsEnabled: {enabled} (Enable Mod {ModSettings.On})");
        }

        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose("KeyHintsFeature: started (running " + Running + ", gate " + IsEnabled() + ")");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose("KeyHintsFeature: stopped (running " + Running + ", gate " + IsEnabled() + ")");
        return !Running;
    }
}
