// CargoTabInstaller.cs - clones the last build menu tab into the Cargos tab and registers its piece list.

using System.Collections.Generic;
using System.Reflection;
using CargoToGo.Configuration;
using CargoToGo.Core;
using HarmonyLib;
using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CargoToGo.Features.CargoTab.Infrastructure;

/// <summary>Adds the Cargos tab to the build menu (index = list index = button index, like vanilla).</summary>
internal static class CargoTabInstaller
{
    private const string CloneName = "CargoToGoTab";

    private static readonly FieldInfo F_Lists = AccessTools.Field(typeof(BuildUi), "m_pieceLists");
    private static readonly FieldInfo F_TabButtons = AccessTools.Field(typeof(BuildUi), "m_tabButtons");
    private static readonly FieldInfo F_TabContainer = AccessTools.Field(typeof(BuildUi), "m_tabContainer");
    private static readonly FieldInfo F_TabHandler = AccessTools.Field(typeof(BuildUi), "m_tabHandler");
    private static readonly MethodInfo M_SelectPieceList = AccessTools.Method(typeof(BuildUi), "SelectPieceList");
    private static readonly MethodInfo M_UpdatePieceButtons = AccessTools.Method(typeof(BuildUi), "UpdatePieceButtons");

    /// <summary>The name the clone of the last tab gets (the layout keeps it last).</summary>
    internal static string TabObjectName => CloneName;

    internal static void Install(BuildUi ui)
    {
        string blocker = SettingsBlocker() ?? MembersBlocker();
        MenuParts parts = blocker == null ? ReadParts(ui) : null;
        blocker = blocker ?? parts.Blocker();
        if (blocker == null)
        {
            AddTab(ui, parts);
        }
        else
        {
            ModLog.Info("Cargos tab not added: " + blocker);
        }
    }

    /// <summary>Asks the game to rebuild the piece grid (after the held cargos changed).</summary>
    internal static void UpdatePieceButtons(BuildUi ui)
    {
        M_UpdatePieceButtons?.Invoke(ui, null);
        ModLog.Verbose($"CargoTabInstaller.UpdatePieceButtons: grid rebuild asked ({M_UpdatePieceButtons != null})");
    }

    /// <summary>Why the settings keep the tab out, or null.</summary>
    private static string SettingsBlocker()
    {
        bool wanted = ModSettings.On && ModSettings.ShowCargoTab.Value;
        string blocker = wanted
            ? null
            : "EnableMod " + ModSettings.On + ", ShowCargoTab " + ModSettings.ShowCargoTab.Value;
        ModLog.Verbose("CargoTabInstaller.SettingsBlocker: " + (blocker ?? "none"));
        return blocker;
    }

    /// <summary>Why the game's BuildUi no longer has the members we need, or null.</summary>
    private static string MembersBlocker()
    {
        bool fields = F_Lists != null && F_TabButtons != null && F_TabContainer != null && F_TabHandler != null;
        bool methods = M_SelectPieceList != null && M_UpdatePieceButtons != null;
        string blocker = fields && methods
            ? null
            : "BuildUi has changed (found: lists " + (F_Lists != null) + ", buttons " + (F_TabButtons != null) +
              ", container " + (F_TabContainer != null) + ", handler " + (F_TabHandler != null) +
              ", SelectPieceList " + (M_SelectPieceList != null) + ", UpdatePieceButtons " +
              (M_UpdatePieceButtons != null) + "). Game version incompatible?";
        if (blocker != null)
        {
            ModLog.Error("Cargos tab: " + blocker);
        }

        ModLog.Verbose("CargoTabInstaller.MembersBlocker: " + (blocker ?? "none"));
        return blocker;
    }

    private static MenuParts ReadParts(BuildUi ui)
    {
        var parts = new MenuParts(F_Lists.GetValue(ui) as List<IPieceList>, F_TabButtons.GetValue(ui) as List<Button>,
            F_TabContainer.GetValue(ui) as RectTransform, F_TabHandler.GetValue(ui) as TabHandler);
        ModLog.Verbose("CargoTabInstaller.ReadParts: " + parts);
        return parts;
    }

    private static void AddTab(BuildUi ui, MenuParts parts)
    {
        Button template = parts.Buttons[parts.Buttons.Count - 1];
        GameObject go = Object.Instantiate(template.gameObject, parts.Container);
        go.name = CloneName;
        Button btn = go.GetComponent<Button>();
        if (btn != null)
        {
            Restyle(go, btn);
            Register(ui, parts, btn);
            CargoTabLayout.ReLayout(parts.Container);
            ModLog.Info("Cargos tab added to the build menu (tab index " + CargoTab.Index + ", " +
                        parts.Container.childCount + " tabs).");
        }
        else
        {
            ModLog.Error("Cargos tab: cloned tab '" + go.name + "' has no Button; aborting.");
            Object.Destroy(go);
        }
    }

    /// <summary>
    ///     Gives the clone our label (its Localize components would set "Favorites" again) and no highlight.
    /// </summary>
    private static void Restyle(GameObject go, Button btn)
    {
        foreach (Localize loc in go.GetComponentsInChildren<Localize>(true))
        {
            Object.DestroyImmediate(loc);
        }

        string label = CargoTab.TabLabel;
        foreach (TMP_Text t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            t.text = label;
        }

        foreach (Text t in go.GetComponentsInChildren<Text>(true))
        {
            t.text = label;
        }

        Transform selected = go.transform.Find("Selected");
        selected?.gameObject.SetActive(false);
        btn.interactable = true;
        btn.onClick.RemoveAllListeners();
        ModLog.Verbose($"CargoTabInstaller.Restyle: '{go.name}' labelled '{label}', highlight {selected != null}");
    }

    /// <summary>Adds the list and the button at the same index and makes Q / E cycling include the new tab.</summary>
    private static void Register(BuildUi ui, MenuParts parts, Button btn)
    {
        int index = parts.Lists.Count;
        parts.Lists.Add(new CargoPieceList());
        parts.Buttons.Add(btn);
        btn.onClick.AddListener(delegate { M_SelectPieceList.Invoke(ui, new object[] { index, false }); });
        TabHandler handler = parts.Handler;
        bool cycled = handler != null && handler.m_tabs != null;
        if (cycled)
        {
            handler.m_tabs.Add(
                new TabHandler.Tab { m_button = btn, m_default = false, m_page = null, m_onClick = null });
        }
        else
        {
            ModLog.Warn("Cargos tab: no TabHandler (handler " + (handler != null) + ", tab " + index +
                        "); the tab works with the mouse but Q/E cycling and highlight may not.");
        }

        CargoTab.Index = index;
        CargoTab.InstalledOn = ui;
        ModLog.Verbose($"CargoTabInstaller.Register: tab index {index}, Q/E cycling {cycled}");
    }

    /// <summary>The parts of the build menu the tab is added to.</summary>
    private sealed class MenuParts
    {
        internal MenuParts(List<IPieceList> lists, List<Button> buttons, RectTransform container, TabHandler handler)
        {
            Lists = lists;
            Buttons = buttons;
            Container = container;
            Handler = handler;
            ModLog.Verbose($"MenuParts.MenuParts: {this}");
        }

        internal List<IPieceList> Lists { get; }
        internal List<Button> Buttons { get; }
        internal RectTransform Container { get; }
        internal TabHandler Handler { get; }

        /// <summary>Why the tab cannot be added to these parts, or null.</summary>
        internal string Blocker()
        {
            bool complete = Lists != null && Buttons != null && Container != null && Buttons.Count > 0;
            bool installed = complete && Lists.Exists(l => l is CargoPieceList);
            string blocker = null;
            if (!complete)
            {
                blocker = "build menu structure not as expected (" + this + ")";
                ModLog.Error("Cargos tab: " + blocker + "; the tab was not added.");
            }
            else if (installed)
            {
                blocker = "already installed (" + Lists.Count + " piece lists)";
            }
            else if (Buttons.Count != Lists.Count)
            {
                // Tab index == list index everywhere in vanilla. If another mod broke that, adding ours would select
                // the wrong content.
                blocker = Buttons.Count + " tab buttons but " + Lists.Count + " piece lists (indices kept aligned)";
                ModLog.Warn("Cargos tab: " + blocker + "; the tab was not added.");
            }
            else
            {
                // Complete, not installed yet and the indices line up: nothing blocks the tab.
                blocker = null;
            }

            ModLog.Verbose("MenuParts.Blocker: " + (blocker ?? "none"));
            return blocker;
        }

        public override string ToString()
        {
            string text =
                $"lists {(Lists != null ? Lists.Count : -1)}, buttons {(Buttons != null ? Buttons.Count : -1)}" +
                $", container {Container != null}, handler {Handler != null}";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MenuParts.ToString: " + text);
            }

            return text;
        }
    }
}
