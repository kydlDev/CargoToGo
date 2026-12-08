// CargoTabLayout.cs - shares the width of the build menu's tab row among the vanilla tabs and the Cargos tab.

using System;
using System.Collections.Generic;
using CargoToGo.Core;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.UI;

namespace CargoToGo.Features.CargoTab.Infrastructure;

/// <summary>Five tabs now share the space of four: grid, horizontal layout or hand-placed tabs.</summary>
internal static class CargoTabLayout
{
    /// <summary>A computed tab width at or under this (px) means the measurement went wrong.</summary>
    private const float MinTabWidth = 1f;

    internal static void ReLayout(RectTransform container)
    {
        try
        {
            List<RectTransform> tabs = ActiveTabs(container);
            string how = tabs.Count < 2 ? "fewer than two tabs, nothing to share" : Share(container, tabs);
            LayoutRebuilder.ForceRebuildLayoutImmediate(container);
            ModLog.Verbose($"CargoTabLayout.ReLayout: {tabs.Count} tab(s) in '{container.name}' - {how}");
        }
        catch (Exception e)
        {
            ModLog.Warn("Cargos tab: re-layout failed (the tab still exists): " + e.GetType().Name + ": " + e.Message);
        }
    }

    private static List<RectTransform> ActiveTabs(RectTransform container)
    {
        var tabs = new List<RectTransform>();
        foreach (Transform c in container)
        {
            if (c is RectTransform rt && rt.gameObject.activeSelf)
            {
                tabs.Add(rt);
            }
        }

        ModLog.Verbose($"CargoTabLayout.ActiveTabs: {tabs.Count} of {container.childCount} child(ren) active");
        return tabs;
    }

    /// <summary>Shares the row by whatever layout the container uses; returns which one.</summary>
    private static string Share(RectTransform container, List<RectTransform> tabs)
    {
        GridLayoutGroup glg = container.GetComponent<GridLayoutGroup>();
        HorizontalLayoutGroup hlg = container.GetComponent<HorizontalLayoutGroup>();
        LayoutGroup anyLayout = container.GetComponent<LayoutGroup>();
        string how;
        if (glg != null)
        {
            how = ShareGrid(container, glg, tabs.Count);
        }
        else if (hlg != null)
        {
            how = ShareHorizontal(container, hlg, tabs);
        }
        else
        {
            how = anyLayout == null ? ShareByHand(container, tabs) : "other layout group, left to it";
        }

        ModLog.Verbose("CargoTabLayout.Share: " + how);
        return how;
    }

    private static string ShareGrid(RectTransform container, GridLayoutGroup glg, int n)
    {
        float avail = container.rect.width - glg.padding.left - glg.padding.right - glg.spacing.x * (n - 1);
        if (avail > 0f)
        {
            glg.cellSize = new Vector2(avail / n, glg.cellSize.y);
        }

        if (glg.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
        {
            glg.constraintCount = n;
        }

        string how = $"grid, cell width {glg.cellSize.x} (available {avail}, constraint {glg.constraint})";
        ModLog.Verbose("CargoTabLayout.ShareGrid: " + how);
        return how;
    }

    /// <summary>
    ///     With childControlWidth the layout group shares the width itself; else every tab gets an equal width.
    /// </summary>
    private static string ShareHorizontal(RectTransform container, HorizontalLayoutGroup hlg, List<RectTransform> tabs)
    {
        int n = tabs.Count;
        float avail = container.rect.width - hlg.padding.left - hlg.padding.right - hlg.spacing * (n - 1);
        bool resize = !hlg.childControlWidth && avail > 0f;
        foreach (RectTransform rt in resize ? tabs : new List<RectTransform>())
        {
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, avail / n);
        }

        string how = $"horizontal, resized {resize} (available {avail}, controls width {hlg.childControlWidth})";
        ModLog.Verbose("CargoTabLayout.ShareHorizontal: " + how);
        return how;
    }

    /// <summary>Hand-placed tabs: spread all of them evenly over the span the original ones covered.</summary>
    private static string ShareByHand(RectTransform container, List<RectTransform> tabs)
    {
        tabs.Sort((a, b) => CompareLeft(container, a, b));
        // the clone was appended last; keep it last even if it sits on top of another tab
        RectTransform clone = tabs.Find(r => r.gameObject.name == CargoTabInstaller.TabObjectName);
        if (clone != null)
        {
            tabs.Remove(clone);
            tabs.Add(clone);
        }

        int n = tabs.Count;
        RectTransform first = tabs[0];
        RectTransform last = tabs[n - 2]; // last of the original tabs
        float left = LocalLeft(container, first);
        float right = LocalLeft(container, last) + ScaledWidth(container, last);
        float gap = n > 2 ? Mathf.Max(0f, LocalLeft(container, tabs[1]) - (left + ScaledWidth(container, first))) : 0f;
        float w = (right - left - gap * (n - 1)) / n;
        bool fits = w > MinTabWidth;
        for (int i = 0; fits && i < n; i++)
        {
            tabs[i].SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, left + i * (w + gap), w);
        }

        if (!fits)
        {
            ModLog.Warn("Cargos tab: computed tab width " + w + " is too small; layout left unchanged.");
        }

        string how = $"hand-placed, width {w}, gap {gap}, applied {fits}";
        ModLog.Verbose("CargoTabLayout.ShareByHand: " + how);
        return how;
    }

    private static int CompareLeft(RectTransform container, RectTransform a, RectTransform b)
    {
        int order = LocalLeft(container, a).CompareTo(LocalLeft(container, b));
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoTabLayout.CompareLeft", RuleLog.StatusSeconds,
                $"CargoTabLayout.CompareLeft: {order} for {a.name} / {b.name}");
        }

        return order;
    }

    /// <summary>A tab's width in the container's local units.</summary>
    private static float ScaledWidth(RectTransform container, RectTransform rt)
    {
        float width = rt.rect.width * rt.lossyScale.x / container.lossyScale.x;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoTabLayout.ScaledWidth", RuleLog.StatusSeconds,
                $"CargoTabLayout.ScaledWidth: {width} for {rt.name}");
        }

        return width;
    }

    /// <summary>Left edge of a rect, measured in the container's local space from the container's left edge.</summary>
    private static float LocalLeft(RectTransform container, RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        float left = container.InverseTransformPoint(corners[0]).x - container.rect.xMin;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoTabLayout.LocalLeft", RuleLog.StatusSeconds,
                $"CargoTabLayout.LocalLeft: {left} for {rt.name}");
        }

        return left;
    }
}
