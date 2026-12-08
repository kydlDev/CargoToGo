// ModInstaller.cs - the composition root: the KY hub page and the features in the FeatureRegistry.

using BepInEx.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.AdminView.Infrastructure;
using CargoToGo.Features.CargoTab.Infrastructure;
using CargoToGo.Features.Gravestone.Infrastructure;
using CargoToGo.Features.KeyHints.Infrastructure;
using CargoToGo.Features.Packing.Infrastructure;
using CargoToGo.Features.Repack.Infrastructure;
using CargoToGo.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Core;

namespace CargoToGo.Bootstrap;

/// <summary>
///     Composition root: the mod's KY hub page (title + settings tab) and its features in the FeatureRegistry
///     (MIGRATION_PLAN A4).
/// </summary>
internal sealed class ModInstaller
{
    private readonly ConfigFile _config;

    internal ModInstaller(ConfigFile config)
    {
        _config = config;
        Features = new FeatureRegistry(line => ModLog.Verbose(line));
    }

    internal static ModInstaller Current { get; private set; }
    internal FeatureRegistry Features { get; }

    internal bool Install()
    {
        Current = this;
        bool page = HubTabs.RegisterModPage(_config);
        bool added = true;
        foreach (IFeature feature in new IFeature[]
                 {
                     new PackingFeature(), new RepackFeature(), new KeyHintsFeature(), new CargoTabFeature(),
                     new GravestoneFeature(), new AdminViewFeature()
                 })
        {
            OperationResponse<int> add = Features.Add(feature);
            if (!add.IsSuccess)
            {
                added = false;
                ModLog.Error("ModInstaller: " + add.Reason);
            }
        }

        {
            bool returnedAt32 = page && added && Refresh();
            if (RuleLog.IsOn())
            {
                ModLog.Every("ModInstaller.Install:32", RuleLog.StatusSeconds,
                    $"ModInstaller.Install: returns {returnedAt32} (line 32)");
            }

            return returnedAt32;
        }
    }

    internal bool Refresh()
    {
        OperationResponse<int> r = Features.Refresh();
        if (r.Status == ResponseStatus.Failed)
        {
            ModLog.Warn("ModInstaller: " + r.Reason);
        }
        else
        {
            ModLog.Verbose("ModInstaller: refresh - " + r);
        }

        return r.IsSuccess;
    }

    internal bool Uninstall()
    {
        if (RuleLog.IsOn())
        {
#pragma warning disable S4055 // D-030: log text, not player text
            ModLog.Verbose(
                $"ModInstaller.Uninstall: stopping the features and the hub page of {CargoToGoPlugin.ModGuid}");
#pragma warning restore S4055
        }

        OperationResponse<int> r = Features.StopAll();
        bool gone = HubTabs.UnregisterModPage();
        if (Current == this)
        {
            Current = null;
        }

        {
            bool returnedAt48 = r.IsSuccess && gone;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModInstaller.Uninstall: returns {returnedAt48} (line 48)");
            }

            return returnedAt48;
        }
    }
}
