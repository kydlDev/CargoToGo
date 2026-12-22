// ConfigTextTestHooks.cs - TestLab hooks: every shown setting of the mod has its texts (the check itself is KydlCore's)

using BepInEx.Bootstrap;
using BepInEx.Configuration;
using KydlCore.Common;
using CargoToGo.Bootstrap;

namespace CargoToGo.Testing.TestHooks;

/// <summary>TestLab hooks: every shown setting of the mod has its texts. The check itself is KydlCore's.</summary>
internal static class ConfigTextTestHooks
{
    private static ConfigFile Config => Chainloader.PluginInfos[CargoToGoPlugin.ModGuid].Instance.Config;

    /// <summary>How many texts are missing (0 = all there).</summary>
    [TestHook("CargoToGo.cfgTextMissing")]
    private static int CfgTextMissing() => TestLabSupport.ConfigTextsMissing(Config);

    /// <summary>True when the mod's settings have at least `min` texts.</summary>
    [TestHook("CargoToGo.cfgTextCountAtLeast")]
    private static bool CfgTextCountAtLeast(int min) => TestLabSupport.ConfigTextCount(Config) >= min;

    /// <summary>The text shown for a part of a setting: kind = section, name or desc.</summary>
    [TestHook("CargoToGo.cfgTextShown")]
    private static string CfgTextShown(string section, string key, string kind) =>
        TestLabSupport.ConfigTextShown(Config, section, key, kind);
}
