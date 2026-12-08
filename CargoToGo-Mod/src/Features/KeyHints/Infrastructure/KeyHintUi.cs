// KeyHintUi.cs - builds the Pack cargo / Repack hints in the build-mode key hint bar.

using System;
using CargoToGo.Configuration;
using CargoToGo.Core;
using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CargoToGo.Features.KeyHints.Infrastructure;

/// <summary>
///     Adds "Pack cargo" / "Repack" hints to the build-mode key hint bar. The hints are built from scratch (own layout
///     groups) but copy font, colour and key-chip sprite from an existing hint of the vanilla bar, and sit in a row
///     directly above that bar.
/// </summary>
internal static class KeyHintUi
{
    /// <summary>Frames between two reads of the bound keys (a rebinding shows within about a second).</summary>
    private const int RefreshEveryFrames = 60;

    /// <summary>Seconds between two "showing the key hints" status lines.</summary>
    private const double ShowingStatusSeconds = 5d;

    /// <summary>Space (px) between the Pack and the Repack hint.</summary>
    private const float RowSpacing = 45f;

    /// <summary>Space (px) between a hint's label and its key chip.</summary>
    private const float HintSpacing = 10f;

    /// <summary>Padding (px) left and right of the key text inside its chip, and added to its height.</summary>
    private const float ChipPadding = 12f;

    /// <summary>Smallest gap (px) between the vanilla bar and the row above it.</summary>
    private const float MinRowGap = 10f;

    /// <summary>The gap above the vanilla bar as a share of the bar's height.</summary>
    private const float RowGapFactor = 0.9f;

    /// <summary>Half, for the centre between two edges.</summary>
    private const float Half = 0.5f;

    private static global::KeyHints _builtFor;
    private static GameObject _row, _packHint;
    private static TMP_Text _packKey, _repackKey;
    private static bool _disabled;
    private static int _lastRefresh;

    internal static void Tick(global::KeyHints kh)
    {
        GameObject bh = _disabled || kh == null ? null : kh.m_buildHints;
        if (bh == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("KeyHintUi.Tick:none", RuleLog.StatusSeconds,
                    $"KeyHintUi.Tick: no hints - disabled {_disabled}, kh {kh != null}, build hint bar {bh != null}");
            }

            return;
        }

        try
        {
            TickHints(kh, bh);
        }
        catch (Exception e)
        {
            _disabled = true;
            ModLog.Error("Key hint bar extension failed and was disabled for this session" + " | " + e);
        }
    }

    /// <summary>One frame of the hint row: build it when needed, show or hide it, place it, refresh its keys.</summary>
    private static void TickHints(global::KeyHints kh, GameObject bh)
    {
        bool want = WantHints(bh);
        bool ready = EnsureRow(kh, want);
        if (ready)
        {
            ShowRow(bh, want);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.Tick", ShowingStatusSeconds,
                $"KeyHintUi.Tick: want {want}, row ready {ready}, disabled {_disabled} (pack hint " +
                $"{ModSettings.PackInWorld.Value}, last key refresh frame {_lastRefresh})");
        }
    }

    /// <summary>The hints are wanted: mod and hints on, the vanilla build bar visible, no gamepad in use.</summary>
    private static bool WantHints(GameObject bh)
    {
        bool switchedOn = ModSettings.On && ModSettings.ShowKeyHints.Value;
        bool want = switchedOn && bh.activeInHierarchy && !ZInput.IsGamepadActive();
        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.WantHints", RuleLog.StatusSeconds,
                $"KeyHintUi.WantHints: {want} - switched on {switchedOn}, bar visible {bh.activeInHierarchy}");
        }

        return want;
    }

    /// <summary>
    ///     Builds the row for this hint bar when it is wanted and missing or built for another bar. Returns whether a
    ///     row for this bar exists afterwards (a failed build disables the hints for the session).
    /// </summary>
    private static bool EnsureRow(global::KeyHints kh, bool want)
    {
        bool stale = _row == null || _builtFor != kh;
        if (stale && want)
        {
            if (_row != null)
            {
                Object.Destroy(_row);
            }

            _disabled = !Build(kh);
        }

        bool ready = !_disabled && _row != null && _builtFor == kh;
        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.EnsureRow", RuleLog.StatusSeconds,
                $"KeyHintUi.EnsureRow: stale {stale}, want {want}, disabled {_disabled}, ready {ready}");
        }

        return ready;
    }

    /// <summary>
    ///     Shows or hides the row; a shown row is placed above the bar and its keys are refreshed now and then.
    /// </summary>
    private static void ShowRow(GameObject bh, bool want)
    {
        if (_row.activeSelf != want)
        {
            _row.SetActive(want);
        }

        bool refresh = want && Time.frameCount - _lastRefresh > RefreshEveryFrames;
        if (want)
        {
            _packHint.SetActive(ModSettings.PackInWorld.Value);
            Position(bh);
        }

        if (refresh)
        {
            _lastRefresh = Time.frameCount;
            RefreshKeys();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.ShowRow", RuleLog.StatusSeconds,
                $"KeyHintUi.ShowRow: shown {want}, keys refreshed {refresh} (frame {Time.frameCount})");
        }
    }

    // ------------------------------------------------------------------ build
    private static bool Build(global::KeyHints kh)
    {
        GameObject bh = kh.m_buildHints;
        bool hasTemplate = KeyHintTemplate.TryFindHintRoot(bh.transform, out Transform tpl);
        if (!(hasTemplate && KeyHintTemplate.PickTexts(tpl, out TMP_Text label, out TMP_Text key)) &&
            !KeyHintTemplate.FallbackTexts(bh, out label, out key))
        {
            ModLog.Warn("Key hint bar: no TextMeshPro text found under '" + bh.name + "'; hints not added.");
            return false;
        }

        // Vanilla texts may auto-size, so TMP's fontSize property can be wrong; read the size actually rendered.
        float labelSize = KeyHintTemplate.EffectiveSize(label), keySize = KeyHintTemplate.EffectiveSize(key);
        KeyHintTemplate.BalanceSizes(ref labelSize, ref keySize);
        ModLog.Verbose("Key hint font sizes: label " + labelSize + " (property " + label.fontSize + ", autosize " +
                       label.enableAutoSizing + "), key " + keySize + " (property " + key.fontSize + ", autosize " +
                       key.enableAutoSizing + ")");

        Image chipImg = KeyHintTemplate.ChipImageOf(key, bh.transform);
        if (ModLog.DebugOn)
        {
            KeyHintTemplate.DumpHierarchy(bh.transform, tpl, label, key, chipImg);
        }

        CreateRow(bh);
        var style = new HintStyle(label, key, labelSize, keySize, chipImg);
        _packHint = AddHint("Pack", style, Loc.T("cg_hint_pack"), PackKeys(), out _packKey);
        _ = AddHint("Repack", style, Loc.T("cg_hint_repack"), RepackKeys(), out _repackKey);
        _builtFor = kh;
        ModLog.Info("Key hint bar: added Pack/Repack hints (font " + labelSize + "/" + keySize + ")" + (tpl != null
            ? " (style copied from '" + tpl.name + "')."
            : " (no template hint found, used first text style)."));
        return _row != null && _builtFor == kh;
    }

    /// <summary>The empty row (a centred horizontal layout) on the bar's canvas.</summary>
    private static void CreateRow(GameObject bh)
    {
        Canvas canvas = bh.GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.transform : bh.transform.parent;
        _row = new GameObject("CargoToGoHints", typeof(RectTransform));
        _row.layer = bh.layer;
        var rt = (RectTransform)_row.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(Half, Half);
        rt.pivot = new Vector2(Half, 0f);
        HorizontalLayoutGroup hlg = _row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = RowSpacing;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = hlg.childControlHeight = true;
        hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
        ContentSizeFitter fit = _row.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ModLog.Verbose($"KeyHintUi.CreateRow: row under {parent.name} (canvas {canvas != null})");
    }

    private static GameObject AddHint(string name, HintStyle style, string labelText, string keyText,
        out TMP_Text keyOut)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.AddHint(name={name}, style={style}, labelText={labelText}, keyText={keyText})");
        }

        GameObject hint = NewObj("Hint_" + name, _row.transform);
        HorizontalLayoutGroup h = hint.AddComponent<HorizontalLayoutGroup>();
        h.spacing = HintSpacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        TMP_Text l = NewText("Label", hint.transform, style.LabelStyle, style.LabelSize);
        l.text = labelText;
        keyOut = AddChip(hint.transform, style, keyText);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.AddHint: returns {hint} (key text {keyOut.text})");
        }

        return hint;
    }

    /// <summary>
    ///     The key chip of a hint: the copied chip background, padding and the key text; returns the text.
    /// </summary>
    private static TMP_Text AddChip(Transform hint, HintStyle style, string keyText)
    {
        GameObject chip = NewObj("Chip", hint);
        Image chipImg = style.ChipImg;
        if (chipImg != null)
        {
            Image img = chip.AddComponent<Image>();
            img.sprite = chipImg.sprite;
            img.type = chipImg.type;
            img.color = chipImg.color;
            img.raycastTarget = false;
        }

        HorizontalLayoutGroup c = chip.AddComponent<HorizontalLayoutGroup>();
        c.spacing = 0f;
        c.childAlignment = TextAnchor.MiddleCenter;
        c.childControlWidth = c.childControlHeight = true;
        c.childForceExpandWidth = c.childForceExpandHeight = false;
        Spacer(chip.transform, ChipPadding);
        TMP_Text k = NewText("Key", chip.transform, style.KeyStyle, style.KeySize);
        k.text = keyText;
        LayoutElement le = k.gameObject.AddComponent<LayoutElement>();
        le.minHeight = k.preferredHeight + ChipPadding;
        Spacer(chip.transform, ChipPadding);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.AddChip: returns {k} (text {keyText}, chip image {chipImg != null})");
        }

        return k;
    }

    private static GameObject NewObj(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = _row.layer;
        go.transform.SetParent(parent, false);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.NewObj: returns {go} (parent {parent})");
        }

        return go;
    }

    private static void Spacer(Transform parent, float width)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.Spacer(parent={parent}, width={width})");
        }

        GameObject s = NewObj("Spacer", parent);
        LayoutElement le = s.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = width;
    }

    private static TMP_Text NewText(string name, Transform parent, TMP_Text style, float size)
    {
        GameObject go = NewObj(name, parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = style.font;
        t.fontSharedMaterial = style.fontSharedMaterial;
        t.enableAutoSizing = false;
        t.fontSize = size;
        t.fontStyle = style.fontStyle;
        t.color = style.color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = false;
        t.raycastTarget = false;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.NewText: returns {t} (name {name}, style {style}, size {size})");
        }

        return t;
    }

    // ------------------------------------------------------------------ placement / text
    /// <summary>Row sits centred directly above whatever the vanilla build hint bar currently occupies.</summary>
    private static void Position(GameObject buildHints)
    {
        TMP_Text[] texts = buildHints.GetComponentsInChildren<TMP_Text>(false);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        var c = new Vector3[4];
        foreach (TMP_Text t in texts)
        {
            ((RectTransform)t.transform).GetWorldCorners(c);
            foreach (Vector3 corner in c)
            {
                minX = Mathf.Min(minX, corner.x);
                maxX = Mathf.Max(maxX, corner.x);
                minY = Mathf.Min(minY, corner.y);
                maxY = Mathf.Max(maxY, corner.y);
            }
        }

        if (texts.Length > 0)
        {
            float gap = Mathf.Max(MinRowGap, (maxY - minY) * RowGapFactor);
            _row.transform.position = new Vector3((minX + maxX) * Half, maxY + gap, buildHints.transform.position.z);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.Position", RuleLog.StatusSeconds,
                $"KeyHintUi.Position: {texts.Length} bar text(s), row at {_row.transform.position}");
        }
    }

    private static string BoundKey(string action, string fallback)
    {
        string localized = null;
        try
        {
            ZInput z = ZInput.instance;
            string raw = z != null ? z.GetBoundKeyString(action, true) : null;
            localized = string.IsNullOrEmpty(raw) ? null : Localization.instance.Localize(raw);
        }
        catch (Exception e)
        {
            ModLog.Verbose("BoundKey(" + action + ") failed: " + e.GetType().FullName + ": " + e.Message +
                           " - using " + fallback);
        }

        bool usable = !string.IsNullOrEmpty(localized) && !localized.StartsWith("$", StringComparison.Ordinal) &&
                      !localized.StartsWith("[", StringComparison.Ordinal);
        string key = usable ? localized : fallback;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"KeyHintUi.BoundKey: returns {key} for {action} (bound text '{localized}')");
        }

        return key;
    }

    private static string PackKeys()
    {
        string keys = "Ctrl + Alt + " + BoundKey("Attack", "Mouse-1");
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyHintUi.PackKeys", RuleLog.StatusSeconds, $"KeyHintUi.PackKeys: {keys}");
        }

        return keys;
    }

    private static string RepackKeys()
    {
        string keys = "Alt + " + BoundKey("Remove", "Mouse-3");
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyHintUi.RepackKeys", RuleLog.StatusSeconds, $"KeyHintUi.RepackKeys: {keys}");
        }

        return keys;
    }

    private static void RefreshKeys()
    {
        string a = PackKeys();
        if (_packKey.text != a)
        {
            _packKey.text = a;
        }

        string b = RepackKeys();
        if (_repackKey.text != b)
        {
            _repackKey.text = b;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyHintUi.RefreshKeys", RuleLog.StatusSeconds,
                $"KeyHintUi.RefreshKeys: pack '{a}', repack '{b}'");
        }
    }

    /// <summary>
    ///     How a hint looks: the text styles copied from the game's own hints, their sizes and the chip background.
    /// </summary>
    private sealed class HintStyle
    {
        internal HintStyle(TMP_Text labelStyle, TMP_Text keyStyle, float labelSize, float keySize, Image chipImg)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"HintStyle.HintStyle(labelStyle={labelStyle}, keyStyle={keyStyle}, labelSize={labelSize}, " +
                    $"keySize={keySize}, chipImg={chipImg})");
            }

            LabelStyle = labelStyle;
            KeyStyle = keyStyle;
            LabelSize = labelSize;
            KeySize = keySize;
            ChipImg = chipImg;
        }

        internal TMP_Text LabelStyle { get; }
        internal TMP_Text KeyStyle { get; }
        internal float LabelSize { get; }
        internal float KeySize { get; }
        internal Image ChipImg { get; }
    }
}
