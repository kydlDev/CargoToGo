// Plugin.cs - the BepInEx entry point of CargoToGo (log, config, texts, features, Harmony).

using System;
using System.Reflection;
using BepInEx;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.AdminView.Infrastructure;
using CargoToGo.Features.Packing.Infrastructure;
using CargoToGo.Shared;
using HarmonyLib;
using KydlCore.Bootstrap;
using KydlCore.Common;

namespace CargoToGo.Bootstrap;

[BepInPlugin(ModGuid, ModName, ModVersion)]
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
[BepInDependency(AzuCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
// Network check: ModSync.cs (KydlCore 1.3.0 KyNetwork, ClientOnly - MIGRATION_PLAN part 0).
public class CargoToGoPlugin : BaseUnityPlugin
{
    internal const string ModGuid = "com.kydldev.CargoToGo"; // also the config file name: com.kydldev.CargoToGo.cfg
    internal const string ModName = "CargoToGo";
    internal const string ModVersion = "2.0.4";

    private ModInstaller _installer;
    private bool _tickFailed;

    private void Awake()
    {
        ModLog.Init(Logger, ModName, () => ModSettings.Verbose);
        Loc.Register(CgText.En);
        ModSettings.Bind(Config);
        int adminShared =
            ModSync.ShareAdminOnly(Config); // network check + server-decided settings (KydlCore KyNetwork)
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.Verbose;

        ModLog.Info(ModName + " " + ModVersion + " starting. EnableMod=" + ModSettings.EnableMod.Value + " Range=" +
                    ModSettings.ContainerRange.Value + " PullFromContainers=" + ModSettings.PullFromContainers.Value +
                    " UseAzuCraftyBoxes=" + ModSettings.UseAzuCraftyBoxes.Value + " (AzuCraftyBoxes installed: " +
                    AzuCompat.Installed + ")" +
                    " ContainersFirst=" + ModSettings.ContainersFirst.Value + " PackInWorld=" +
                    ModSettings.PackInWorld.Value + " Repack=" + ModSettings.Repack.Value + " PackEffects=" +
                    ModSettings.PackEffects.Value + " ShowKeyHints=" + ModSettings.ShowKeyHints.Value +
                    " ShowCargoTab=" + ModSettings.ShowCargoTab.Value +
                    " AltDestroyAnyPiece=" + ModSettings.AltDestroyAnyPiece.Value + " WeightMultiplier=" +
                    ModSettings.WeightMultiplier.Value);
        try
        {
            var harmony = new Harmony(ModGuid);
            harmony.PatchAll();
            int n = 0;
            foreach (MethodBase m in harmony.GetPatchedMethods())
            {
                n++;
            }

            ModLog.Info("Harmony patched " + n + " methods.");
        }
        catch (Exception e)
        {
            ModLog.Error("Harmony patching failed, the mod will not work" + " | " + e);
        }

        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        KyConfigText.Register(Config); // after the last Bind: F6 / F1 texts come from English.json (1.3.0)
        Config.SettingChanged += (s, e) =>
        {
            if (_installer != null)
            {
                _installer.Refresh();
            }
        };
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag + ", features " +
                       (installed ? "started" : "had failures") + ")");
    }

    private void Update()
    {
        try
        {
            PlayerCargosPage.Tick(); // admin-only F6 tab: added / removed as the admin state changes
        }
        catch (Exception e)
        {
            if (!_tickFailed)
            {
                _tickFailed = true; // once: Update runs every frame
                ModLog.Error("Admin view tick threw - type=" + e.GetType().FullName + ", message=" + e.Message + " | " +
                             e);
            }
        }
    }

    private void OnDestroy()
    {
        PlayerCargosPage.Remove();
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose("Plugin: destroyed (installer released " + (_installer == null) + ")");
    }
}
