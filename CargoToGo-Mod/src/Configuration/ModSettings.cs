// ModSettings.cs - the player config of CargoToGo and its dev-only Tunable values.

using System.Collections;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;
using KydlCore.Common;

namespace CargoToGo.Configuration;

/// <summary>
///     The player config (PROJECT_RULES 11): [General] Enable Mod switches the whole mod, every functionality has its
///     own [Section] Enable, [DebugLog] Enable adds detail lines to the log. All entries also show on the mod's
///     Settings tab in the KY hub.
/// </summary>
internal static class ModSettings
{
    /// One (section, key) pair of the params lists that Old / OldFloat read.
    private const int PairStride = 2;

    /// Default radius (m) of the chest search around the player.
    private const float DefaultContainerRange = 20f;

    private const int DefaultCargoStackSize = 10;

    internal static ConfigEntry<bool> EnableMod { get; private set; }
    internal static ConfigEntry<float> WeightMultiplier { get; private set; }

    // [Containers]: where the materials of a cargo come from
    internal static ConfigEntry<bool> PullFromContainers { get; private set; }
    internal static ConfigEntry<float> ContainerRange { get; private set; }
    internal static ConfigEntry<bool> UseAzuCraftyBoxes { get; private set; }
    internal static ConfigEntry<bool> ContainersFirst { get; private set; }
    internal static ConfigEntry<bool> IncludeVehicles { get; private set; }
    internal static ConfigEntry<int> CargoStackSize { get; private set; }

    // one switch per functionality
    internal static ConfigEntry<bool> PackInWorld { get; private set; }
    internal static ConfigEntry<bool> Repack { get; private set; }
    internal static ConfigEntry<bool> AltDestroyAnyPiece { get; private set; }

    /// Gamepad holds (KydlCore D-177): PackPad = Ctrl+Alt, AltPad = Alt. Hold LT + LB and keep a face button held.
    /// "None" = off.
    internal static KyPadCombo PackPad { get; private set; }

    internal static KyPadCombo AltPad { get; private set; }

    internal static ConfigEntry<bool> PackEffects { get; private set; }
    internal static ConfigEntry<bool> ShowKeyHints { get; private set; }
    internal static ConfigEntry<bool> ShowCargoTab { get; private set; }

    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// <summary>
    ///     Is the mod switched on ([General] Enable Mod)? Off = inert: no packing, no repacking, no hints, no tab.
    ///     Cargos you already hold stay safe (they can still be unpacked, and still cannot be lost into a chest or the
    ///     ground).
    /// </summary>
    internal static bool On => EnableMod == null || EnableMod.Value;

    internal static bool Verbose => DebugLog != null && DebugLog.Value;

    /// The orphaned lines of the config file (entries that are still in the file but no longer bound), or null when
    /// this BepInEx build has no such member.
    private static IDictionary Orphans(ConfigFile c)
    {
        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
#pragma warning disable S3011 // D-030: OrphanedEntries has no public accessor
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
#pragma warning restore S3011
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Orphans: member found {orphans != null}, orphaned lines {dict?.Count ?? 0}");
        }

        return dict;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        IDictionary dict = Orphans(c);
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += PairStride)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                {
                    bool returnedAt50 = b;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose($"ModSettings.Old: returns {returnedAt50} (line 50)");
                    }

                    return returnedAt50;
                }
            }
        }

        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.Old: returns true (line 54) - inputs (c={c})");
            }

            return true;
        }
    }

    /// The number the player had in an entry that was renamed (still in the file as an orphan before DropRemoved
    /// deletes it): the first of the given (section, key, section, key, ...) pairs that holds a number; the fallback
    /// when there is none.
    private static float OldFloat(ConfigFile c, float fallback, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.OldFloat(c={c}, fallback={fallback})");
        }

        IDictionary dict = Orphans(c);
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += PairStride)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            float f;
            if (dict.Contains(def) && float.TryParse((dict[def] as string ?? "").Trim(), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out f))
            {
                {
                    float returnedAt70 = f;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose($"ModSettings.OldFloat: returns {returnedAt70} (line 70)");
                    }

                    return returnedAt70;
                }
            }
        }

        {
            float returnedAt74 = fallback;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.OldFloat: returns {returnedAt74} (line 74)");
            }

            return returnedAt74;
        }
    }

    internal static void Bind(ConfigFile c)
    {
        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Master switch. Off = CargoToGo does nothing new (no packing, repacking, key hints or tab); cargos " +
                "you already carry stay safe and can still be unpacked."));

        PullFromContainers = c.Bind("General", "Enable Containers", Old(c, "Containers", "Enable"),
            "Allow packing materials from nearby chests.");
        ContainerRange = c.Bind("Containers", "Range", DefaultContainerRange,
            "Radius (m) around the player to search for chests when packing a cargo. 0 turns CargoToGo's own search " +
            "off (combine with UseAzuCraftyBoxes to rely only on AzuCraftyBoxes' range).");
        UseAzuCraftyBoxes = c.Bind("Containers", "UseAzuCraftyBoxes", true,
            "If AzuCraftyBoxes is installed, also pack from the containers it reaches: its own Container Range, " +
            "chest toggles, item include/exclude rules, 'leave one', drawers and bags. Works even when Range is " +
            "0. Needs Containers Enable.");
        ContainersFirst = c.Bind("Containers", "ContainersFirst", true,
            "Take materials from chests before the player's inventory.");
        IncludeVehicles = c.Bind("Containers", "IncludeCartsAndShips", true,
            "Also pack from the storage of carts and ships in range. A cart somebody else is pulling is skipped.");
        CargoStackSize = c.Bind("General", "Cargo stack size", DefaultCargoStackSize,
            new ConfigDescription("How many cargos of the same piece share one inventory slot (1 = no stacking). " +
                                  "Needs a game restart.", new AcceptableValueRange<int>(1, StackRules.MaxStackSize)));

        PackInWorld = c.Bind("General", "Enable Pack In World", Old(c, "PackInWorld", "Enable"),
            "Ctrl+Alt + left click with a piece selected (in the world) packs a cargo instead of placing the piece.");
        Repack = c.Bind("General", "Enable Repack", Old(c, "Repack", "Enable"),
            "ALT + destroy turns a piece that was built from a cargo back into a cargo.");
        PackPad = KyPadCombo.Bind(c, "General", "PackPad", "JoyLTrigger+JoyLBumper+JoyButtonX",
            "Gamepad: hold LT + LB + X while you place / destroy, the same as holding Ctrl + Alt (pack a piece into " +
            "a cargo, unpack a cargo).");
        AltPad = KyPadCombo.Bind(c, "Repack", "AltPad", "JoyLTrigger+JoyLBumper+JoyButtonY",
            "Gamepad: hold LT + LB + Y, the same as holding Alt (destroying a piece returns a cargo).");
        AltDestroyAnyPiece = c.Bind("Repack", "AnyPiece", false,
            "ALT + destroy returns a cargo even for pieces that were not built from a cargo.");
        PackEffects = c.Bind("General", "Enable Effects", Old(c, "Effects", "Enable"),
            "Play build dust / sound / the piece's break effect when a cargo is packed.");
        ShowKeyHints = c.Bind("General", "Enable Key Hints", Old(c, "KeyHints", "Enable"),
            "Show the Pack cargo / Repack shortcuts in the build-mode key hint bar (keyboard only).");
        ShowCargoTab = c.Bind("General", "Enable Cargo Tab", Old(c, "CargoTab", "Enable"),
            "Add a 5th \"Cargos\" tab to the build menu that lists the pieces you currently hold a cargo for. Needs " +
            "a game restart.");
        // last in [General] (user 2026-11-17): bound after every switch, and the F1 order tag puts it at the bottom
        WeightMultiplier = c.Bind("General", "Weight multiplier",
            OldFloat(c, 1f, "General", "Weight multiplier", "General", "WeightMultiplier"),
            ConfigOrder.Last("Cargo weight = contents weight x this. Needs a game restart."));

        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Also write DEBUG lines (blocked actions, tagging, ...) to the BepInEx log.");
        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value ? ", the mod is on" : ", the mod is inert"));
    }
}
