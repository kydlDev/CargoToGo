// LargeBaseTestHooks.cs - TEST ONLY: what does looking for materials cost in a big base?

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CargoToGo.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): builds a field of walls and chests and
///     times the search for materials, which runs every frame while the pack buttons are held.
/// </summary>
internal static class LargeBaseTestHooks
{
    private const int Columns = 40;
    private const int Decimals = 2;
    private const float FirstRowMetres = 3f;
    private const float SpacingMetres = 1f;

    private static readonly List<GameObject> Built = new();

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("CargoToGo.largeBuild")]
    private static string Build(string prefab, int count)
    {
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        for (int i = 0; source != null && i < count; i++)
        {
            int place = Built.Count;
            float dx = (place % Columns - Columns / 2f) * SpacingMetres;
            float dz = FirstRowMetres + place / Columns * SpacingMetres;
            Built.Add(Object.Instantiate(source, TestArena.InFront(dx, dz), Quaternion.identity));
        }

        string text = source != null ? "built " + count : "Failed: no prefab " + prefab;
        ModLog.Info($"LargeBase: {text}, {Built.Count} in all");
        return text;
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("CargoToGo.largeClear")]
    private static string Clear()
    {
        List<GameObject> left = Built.Where(go => go != null).ToList();
        left.ForEach(ZNetScene.instance.Destroy);
        Built.Clear();
        ModLog.Info($"LargeBase: cleared {left.Count} piece(s)");
        return "cleared " + left.Count;
    }

    /// The longest of `times` searches in milliseconds, each as in a new frame. Expected outcome: a small number.
    [TestHook("CargoToGo.largeSearchMs")]
    private static double SearchMs(int times)
    {
        Player player = Player.m_localPlayer;
        var took = new List<double>();
        int sources = 0;
        for (int i = 0; i < times; i++)
        {
            AccessTools.Field(typeof(PackSources), "_cacheFrame").SetValue(null, -1);
            AccessTools.Field(typeof(PackSources), "_sourcesFrame").SetValue(null, -1);
            var watch = Stopwatch.StartNew();
            sources = PackSources.Sources(player).Count;
            took.Add(watch.Elapsed.TotalMilliseconds);
        }

        double longest = took.Max();
        ModLog.Info(string.Format(CultureInfo.InvariantCulture,
            "LargeBase result: {0} searches among {1} built piece(s), {2} sources: mean {3:0.00} ms, longest " +
            "{4:0.00} ms", times, Built.Count, sources, took.Average(), longest));
        return Math.Round(longest, Decimals);
    }
}
