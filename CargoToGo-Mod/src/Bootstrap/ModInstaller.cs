// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using CargoToGo.Features.AdminView.Infrastructure;
using CargoToGo.Features.CargoTab.Infrastructure;
using CargoToGo.Features.Gravestone.Infrastructure;
using CargoToGo.Features.KeyHints.Infrastructure;
using CargoToGo.Features.Packing.Infrastructure;
using CargoToGo.Features.Repack.Infrastructure;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace CargoToGo.Bootstrap;

/// <summary>
///     The start and the end of the mod: its page in the F6 menu and its features (how that works: KydlCore's
///     KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    internal ModInstaller(ConfigFile config) : base(CargoToGoPlugin.ModGuid, "Cargo To Go", config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features = new IFeature[]
        {
            new PackingFeature(),
            new RepackFeature(),
            new KeyHintsFeature(),
            new CargoTabFeature(),
            new GravestoneFeature(),
            new AdminViewFeature()
        };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
