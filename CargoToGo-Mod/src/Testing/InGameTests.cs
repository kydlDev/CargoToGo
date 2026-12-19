// InGameTests.cs - the in-game tests Kydl.GameProbe runs by name.

using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Bootstrap;
using CargoToGo.Configuration;
using CargoToGo.Features.Packing.Domain;
using CargoToGo.Features.Packing.Infrastructure;
using CargoToGo.Shared;
using KydlCore.Bootstrap;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`) and by the TestLab hook CargoToGo.selftest. Startup_* at the main menu; World_* 5 s after a world
///     is loaded. Each returns "PASS: ..." / "FAIL: ..." / "SKIP: ..." with the numbers that decided it. Read-only.
/// </summary>
internal static class InGameTests
{
    private const string CoreGuid = "com.kydldev.KydlCore";

    /// Largest weight difference (kg) between a cargo and its materials that still counts as equal.
    private const float WeightTolerance = 0.01f;

    internal static string Startup_ConfigBound()
    {
        bool bound = ModSettings.ContainerRange != null && ModSettings.PullFromContainers != null &&
                     ModSettings.WeightMultiplier != null;
        return bound
            ? "PASS: config bound (ContainerRange " + ModSettings.ContainerRange.Value + " m, weight x" +
              ModSettings.WeightMultiplier.Value + ")"
            : "FAIL: the config entries are not bound";
    }

    /// The config rule (PROJECT_RULES 11): [General] Enable Mod and [DebugLog] Enable exist, the mod is on.
    internal static string Startup_ConfigRules()
    {
        if (ModSettings.EnableMod == null || ModSettings.DebugLog == null)
        {
            return "FAIL: ModSettings.Bind did not run (EnableMod / DebugLog null)";
        }

        return ModSettings.On
            ? "PASS: EnableMod on, debug log " + ModSettings.DebugLog.Value
            : "SKIP: EnableMod is off in the config";
    }

    /// KydlCore (hard dependency) is loaded: it owns the KY hub (F6) with this mod's Settings tab.
    internal static string Startup_CoreLoaded()
    {
        bool loaded = Chainloader.PluginInfos.ContainsKey(CoreGuid);
        ModLog.Verbose("InGameTests: Startup_CoreLoaded " + loaded);
        return loaded
            ? "PASS: " + CoreGuid + " is loaded"
            : "FAIL: " +
              CoreGuid +
              " is not loaded (this mod requires it)";
    }

    /// All player-facing texts are registered (a missing key would show as the raw key in game).
    internal static string Startup_TextsRegistered()
    {
        var missing = new List<string>();
        foreach (KeyValuePair<string, string> kv in CgText.En)
        {
            if (string.IsNullOrEmpty(Loc.T(kv.Key)) || Loc.T(kv.Key) == kv.Key)
            {
                missing.Add(kv.Key);
            }
        }

        return missing.Count == 0
            ? "PASS: " + CgText.En.Count + " texts registered"
            : "FAIL: not translated: " + string.Join(", ", missing.ToArray());
    }

    /// One cargo item exists in the item database for pieces of the hammer (CargoFactory.Ensure ran).
    internal static string World_CargoItemsExist()
    {
        ObjectDB db = ObjectDB.instance;
        if (db == null)
        {
            return "FAIL: no ObjectDB in a loaded world";
        }

        int n = 0;
        foreach (GameObject go in db.m_items)
        {
            if (go != null && CargoNames.IsCargo(go.name))
            {
                n++;
            }
        }

        ModLog.Verbose("InGameTests: World_CargoItemsExist " + n);
        return n > 0
            ? "PASS: " + n + " cargo item(s) in the ObjectDB"
            : "FAIL: no " + CargoFactory.PrefabPrefix + "* item in the ObjectDB";
    }

    /// Every cargo is consistent with the piece it stands for: the piece exists and has materials, the weight is the
    /// materials' weight times the multiplier, the portal flag is exactly "every material may pass a portal", it is a
    /// single non-stacking item.
    internal static string World_CargoContentsConsistent()
    {
        ObjectDB db = ObjectDB.instance;
        if (db == null || ZNetScene.instance == null)
        {
            return "SKIP: no world";
        }

        int checkedCount = 0;
        var bad = new StringBuilder();
        foreach (GameObject go in db.m_items)
        {
            if (go != null && CargoNames.IsCargo(go.name))
            {
                checkedCount++;
                AppendCargoProblems(go, bad);
            }
        }

        if (checkedCount == 0)
        {
            return "FAIL: no cargo to check";
        }

        return bad.Length == 0 ? "PASS: " + checkedCount + " cargo(s) match their pieces" : "FAIL: " + bad;
    }

    /// Appends what is wrong with one cargo item (nothing when it matches its piece).
    private static void AppendCargoProblems(GameObject go, StringBuilder bad)
    {
        ItemDrop drop = go.GetComponent<ItemDrop>();
        Piece piece = CargoLookup.PieceFromTables(CargoNames.PieceOf(go.name));
        if (drop == null)
        {
            bad.Append(go.name).Append(": no ItemDrop; ");
        }
        else if (piece == null)
        {
            bad.Append(go.name).Append(": piece prefab not in ZNetScene; ");
        }
        else if (piece.m_resources == null || piece.m_resources.Length == 0)
        {
            bad.Append(go.name).Append(": piece has no materials (")
                .Append(piece.m_resources == null ? "null" : "0").Append("); ");
        }
        else
        {
            AppendContentProblems(go.name, drop.m_itemData.m_shared, piece, bad);
        }
    }

    /// Appends the weight, portal, stack and name problems of a cargo whose piece has materials.
    private static void AppendContentProblems(string name, ItemDrop.ItemData.SharedData sd, Piece piece,
        StringBuilder bad)
    {
        float weight = MaterialWeight(piece) * ModSettings.WeightMultiplier.Value;
        if (Math.Abs(sd.m_weight - weight) > WeightTolerance)
        {
            bad.Append(name).Append(": weight ").Append(sd.m_weight).Append(" != ").Append(weight).Append("; ");
        }

        if (sd.m_teleportable != CargoFactory.ContentsTeleportable(piece, out string _))
        {
            bad.Append(name).Append(": teleportable flag wrong; ");
        }

        if (sd.m_maxStackSize != StackRules.StackSize(ModSettings.CargoStackSize.Value) || sd.m_autoStack)
        {
            bad.Append(name).Append(": stack size ").Append(sd.m_maxStackSize).Append(" is not the setting; ");
        }

        if (!sd.m_name.StartsWith(CargoNames.NamePrefix, StringComparison.Ordinal))
        {
            bad.Append(name).Append(": name without prefix; ");
        }
    }

    /// The summed weight (kg) of the piece's materials, before the weight multiplier.
    private static float MaterialWeight(Piece piece)
    {
        float weight = 0f;
        foreach (Piece.Requirement r in piece.m_resources)
        {
            if (r.m_resItem != null && r.m_amount > 0)
            {
                weight += r.m_amount * r.m_resItem.m_itemData.m_shared.m_weight;
            }
        }

        return weight;
    }
}
