// KeyHintTemplate.cs - reads the vanilla key hint bar the Pack / Repack hints copy their look from.

using System;
using System.Collections.Generic;
using CargoToGo.Core;
using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CargoToGo.Features.KeyHints.Infrastructure;

/// <summary>
///     Finds a vanilla hint of the build bar and reads its label / key texts, their rendered sizes and the key chip
///     background; writes the bar's hierarchy to the debug log.
/// </summary>
internal static class KeyHintTemplate
{
    /// <summary>A text smaller than this share of the other one is implausible (auto-size read wrong).</summary>
    private const float MinSizeRatio = 0.6f;

    /// <summary>Most lines the debug dump of the hint bar writes.</summary>
    private const int MaxDumpLines = 150;

    /// <summary>The label and key texts of a vanilla hint: the left one is the label (by screen position).</summary>
    internal static bool PickTexts(Transform tpl, out TMP_Text label, out TMP_Text key)
    {
        var t = new List<TMP_Text>(tpl.GetComponentsInChildren<TMP_Text>(false));
        if (t.Count != 2)
        {
            t = new List<TMP_Text>(tpl.GetComponentsInChildren<TMP_Text>(true));
        }

        bool found = t.Count >= 2;
        bool swapped = found && t[0].transform.position.x > t[1].transform.position.x + 1f;
        int labelAt = swapped ? 1 : 0;
        label = found ? t[labelAt] : null;
        key = found ? t[1 - labelAt] : null;
        ModLog.Verbose(
            $"KeyHintTemplate.PickTexts: template {tpl.name}, texts {t.Count}, found {found}, swapped {swapped}");
        return found;
    }

    /// <summary>No usable template hint: the first text under the bar is used for label and key alike.</summary>
    internal static bool FallbackTexts(GameObject bh, out TMP_Text label, out TMP_Text key)
    {
        TMP_Text[] any = bh.GetComponentsInChildren<TMP_Text>(true);
        label = key = any.Length > 0 ? any[0] : null;
        ModLog.Verbose($"KeyHintTemplate.FallbackTexts: {any.Length} text(s) under {bh.name}");
        return label != null;
    }

    /// <summary>
    ///     An implausibly small size (under <see cref="MinSizeRatio" /> of the other) takes the other size.
    /// </summary>
    internal static void BalanceSizes(ref float labelSize, ref float keySize)
    {
        if (labelSize < keySize * MinSizeRatio)
        {
            labelSize = keySize;
        }

        if (keySize < labelSize * MinSizeRatio)
        {
            keySize = labelSize;
        }

        ModLog.Verbose($"KeyHintTemplate.BalanceSizes: label {labelSize}, key {keySize}");
    }

    /// <summary>The chip background: the first Image from the key text up to (not including) the bar.</summary>
    internal static Image ChipImageOf(TMP_Text key, Transform bar)
    {
        Image chip = null;
        for (Transform t = key.transform; chip == null && t != null && t != bar; t = t.parent)
        {
            chip = t.GetComponent<Image>();
        }

        ModLog.Verbose($"KeyHintTemplate.ChipImageOf: key {key.name} - chip {(chip != null ? chip.name : "<none>")}");
        return chip;
    }

    // A Transform enumerates its children, so a null return reads as a null collection (S1168): the hint root comes
    // back through an out parameter instead.
    internal static bool TryFindHintRoot(Transform root, out Transform found)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintTemplate.TryFindHintRoot(root={root})");
        }

        // Breadth-first walk (List + index instead of Queue<T>, which fails to resolve against the game reference set).
        var q = new List<Transform>();
        foreach (Transform c in root)
        {
            q.Add(c);
        }

        found = null;
        for (int i = 0; found == null && i < q.Count; i++)
        {
            Transform t = q[i];
            if (t.gameObject.activeInHierarchy)
            {
                found = t.GetComponentsInChildren<TMP_Text>(false).Length == 2 ? t : null;
                AddChildren(t, q);
            }
        }

        bool hasRoot = found != null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"KeyHintTemplate.TryFindHintRoot: returns {hasRoot}, found {found} (searched under {root})");
        }

        return hasRoot;
    }

    internal static void AddChildren(Transform t, List<Transform> q)
    {
        foreach (Transform c in t)
        {
            q.Add(c);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"KeyHintTemplate.AddChildren: {t.childCount} child(ren) of {t.name} queued ({q.Count} total)");
        }
    }

    /// <summary>The point size a TMP text is really drawn with (handles auto-sizing).</summary>
    internal static float EffectiveSize(TMP_Text t)
    {
        float size = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        try
        {
            t.ForceMeshUpdate();
            TMP_TextInfo ti = t.textInfo;
            bool hasChars = ti != null && ti.characterCount > 0;
            bool hasInfo = hasChars && ti.characterInfo != null && ti.characterInfo.Length > 0;
            if (hasInfo && ti.characterInfo[0].pointSize > 1f)
            {
                size = ti.characterInfo[0].pointSize;
            }
        }
        catch (Exception e)
        {
            ModLog.Verbose("EffectiveSize failed: " + e.GetType().FullName + ": " + e.Message +
                           " - using the font size property");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"KeyHintTemplate.EffectiveSize: returns {size} for {t.name} (autosize {t.enableAutoSizing})");
        }

        return size;
    }

    // ------------------------------------------------------------------ diagnostics (VerboseLogging only)
    internal static void DumpHierarchy(Transform root, Transform tpl, TMP_Text label, TMP_Text key, Image chip)
    {
        int lines = 0;
        ModLog.Verbose("KeyHints dump: template=" + (tpl != null ? tpl.name : "none") + " label=" + label.name +
                       " key=" + key.name + " chipImage=" + (chip != null ? chip.name : "none"));
        Walk(root, 0, ref lines);
    }

    internal static void Walk(Transform t, int depth, ref int lines)
    {
        if (lines++ > MaxDumpLines)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"KeyHintTemplate.Walk: dump cut at {MaxDumpLines} lines (t={t}, depth={depth})");
            }

            return;
        }

        TMP_Text tmp = t.GetComponent<TMP_Text>();
        var comps = new List<string>();
        foreach (Component c in t.GetComponents<Component>())
        {
            if (c != null)
            {
                comps.Add(c.GetType().Name);
            }
        }

        ModLog.Verbose("KeyHints dump: " + new string('.', depth) + t.name + " active=" + t.gameObject.activeSelf +
                       " [" + string.Join(",", comps.ToArray()) + "]" +
                       (tmp != null ? " text='" + tmp.text + "'" : ""));
        foreach (Transform c in t)
        {
            Walk(c, depth + 1, ref lines);
        }
    }
}
