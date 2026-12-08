// Cargotab.cs - the Cargos tab content of the build menu: one button per piece the player holds a cargo for.

using System;
using System.Collections.Generic;
using System.Reflection;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.CargoTab.Infrastructure;

// ====================================================================================================
// The 5th tab ("Cargos") of the hammer / build menu.
//
// How vanilla builds that menu (verified by reading assembly_valheim.dll):
//   BuildUi keeps a List<IPieceList> m_pieceLists - one entry per tab (Categories, Materials, Recent, Favorites). Every
//   tab button is a child of BuildUi.m_tabContainer and is also listed in BuildUi.m_tabButtons and in TabHandler.m_tabs
//   (same index everywhere). Clicking button i calls BuildUi.SelectPieceList(i), which later calls
//   IPieceList.GetAvailablePiecesWithTag(...) to fill the piece grid. The grid is only rebuilt by vanilla when the
//   number of *available pieces* changes, so a list whose content depends on the inventory (like ours) has to trigger
//   its own refresh.
//
// What we do:
//   1. CargoPieceList : IPieceList -> pieces (of the current build tool) for which the player holds a cargo.
//   2. Postfix on BuildUi.Awake -> clone the last tab button, add it as tab index 4, register the list
//                                  (CargoTabInstaller, layout in CargoTabLayout).
//   3. Postfix on BuildUi.Update -> while the Cargos tab is open, rebuild the grid whenever the set of
//                                      cargos in the player's inventory changes (cargo used / destroyed / packed).
// ====================================================================================================

/// <summary>
///     Tab content: one button per piece the player currently holds a cargo for. No tag sidebar (like "Recent").
/// </summary>
internal sealed class CargoPieceList : IPieceList
{
    /// <summary>The tag id the game uses for "no tag".</summary>
    private const int NoTag = -1;

    public string DisplayName => CargoTab.TabLabel;
    public bool ShowTags => false;
    public bool CanCustomizeTags => false;
    public int TagCount => 0;

    public string GetTagDisplayName(int index)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoPieceList.GetTagDisplayName", RuleLog.StatusSeconds,
                $"CargoPieceList.GetTagDisplayName(index={index}): \"\" (the Cargos tab has no tags)");
        }

        return "";
    }

    public int GetTagIdByIndex(int index)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoPieceList.GetTagIdByIndex", RuleLog.StatusSeconds,
                $"CargoPieceList.GetTagIdByIndex(index={index}): {NoTag} (the Cargos tab has no tags)");
        }

        return NoTag;
    }

    public int TagSeparatorIndex => NoTag;

    public void UpdateAvailableTags(PieceTable pieceTable)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoPieceList.UpdateAvailableTags", RuleLog.StatusSeconds,
                $"CargoPieceList.UpdateAvailableTags(pieceTable={pieceTable?.name}): nothing to do (no tags)");
        }
    }

    public void GetAvailablePiecesWithTag(int tagId, PieceTable pieceTable, IList<Piece> resultOut)
    {
        try
        {
            Player player = Player.m_localPlayer;
            List<string> names = CargoTab.CargoPieceNames(player != null ? player.GetInventory() : null);
            CargoTab.LastSignature = CargoTab.Signature(names); // so the poller only refreshes on real changes
            bool tableReady = pieceTable != null && pieceTable.m_pieces != null &&
                              pieceTable.m_availablePieces != null;
            if (names.Count > 0 && tableReady)
            {
                AddHeldPieces(pieceTable, names, resultOut);
            }

            ModLog.Verbose($"Cargos tab: {resultOut.Count} piece(s) listed for {names.Count} distinct cargo type(s) " +
                           $"in the inventory (tag {tagId}, table ready {tableReady}).");
        }
        catch (Exception e)
        {
            ModLog.Error("CargoPieceList.GetAvailablePiecesWithTag failed" + " | " + e);
        }
    }

    /// <summary>
    ///     Walks the table in its own order (so the tab looks like the "Show All" list of the hammer) and adds every
    ///     available piece the player holds a cargo for.
    /// </summary>
    private static void AddHeldPieces(PieceTable pieceTable, List<string> names, IList<Piece> resultOut)
    {
        foreach (GameObject go in pieceTable.m_pieces)
        {
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            bool listed = piece != null && pieceTable.m_availablePieces.Contains(piece) &&
                          names.Contains(Utils.GetPrefabName(go));
            if (listed)
            {
                resultOut.Add(piece);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CargoPieceList.AddHeldPieces: {resultOut.Count} of {pieceTable.m_pieces.Count} " +
                           $"table piece(s) listed for {names.Count} cargo name(s)");
        }
    }
}

/// <summary>What the player holds as cargo, and the live refresh of the open Cargos tab.</summary>
internal static class CargoTab
{
    /// <summary>Seconds between two inventory polls while the Cargos tab is open (about 5 per second).</summary>
    private const float PollSeconds = 0.2f;

    private static readonly FieldInfo F_CurrentList = AccessTools.Field(typeof(BuildUi), "m_currentPieceList");

    private static float _nextPoll;

    /// <summary>The tab's label, in the player's language.</summary>
    internal static string TabLabel => Loc.T("cg_tab_cargos");

    /// <summary>Index of our tab in BuildUi.m_pieceLists, or -1 when it was not installed.</summary>
    internal static int Index { get; set; } = -1;

    /// <summary>The build menu the tab was added to.</summary>
    internal static BuildUi InstalledOn { get; set; }

    /// <summary>Signature of the cargos seen the last time the list was built.</summary>
    internal static string LastSignature { get; set; } = "";

    // ------------------------------------------------------------------ what the player holds
    /// <summary>Distinct piece prefab names of every cargo in the inventory (first-seen order).</summary>
    internal static List<string> CargoPieceNames(Inventory inv)
    {
        var list = new List<string>();
        List<ItemDrop.ItemData> items = inv != null ? inv.GetAllItems() : new List<ItemDrop.ItemData>();
        foreach (ItemDrop.ItemData it in items)
        {
            string n = CargoFactory.IsCargo(it) ? CargoFactory.PieceNameOf(it) : null;
            if (n != null && !list.Contains(n))
            {
                list.Add(n);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CargoTab.CargoPieceNames: {list.Count} name(s) from {items.Count} item(s) " +
                           $"(inventory {inv != null})");
        }

        return list;
    }

    internal static string Signature(List<string> names)
    {
        var copy = new List<string>(names);
        copy.Sort(StringComparer.Ordinal);
        string signature = string.Join("|", copy.ToArray());
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CargoTab.Signature: returns '{signature}' for {names.Count} name(s)");
        }

        return signature;
    }

    /// <summary>Adds the Cargos tab to a freshly built build menu (see <see cref="CargoTabInstaller" />).</summary>
    internal static void Install(BuildUi ui)
    {
        Index = -1;
        InstalledOn = null;
        CargoTabInstaller.Install(ui);
        ModLog.Verbose($"CargoTab.Install: tab index {Index}, installed {InstalledOn != null}");
    }

    // ------------------------------------------------------------------ live refresh
    /// <summary>
    ///     Called every frame from BuildUi.Update. Cheap: only polls the inventory ~5x per second while the Cargos tab
    ///     is shown.
    /// </summary>
    internal static void Tick(BuildUi ui)
    {
        bool due = Index >= 0 && ui != null && InstalledOn == ui && Time.unscaledTime >= _nextPoll;
        if (!due)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("CargoTab.Tick:idle", RuleLog.StatusSeconds,
                    $"CargoTab.Tick: nothing to poll (tab index {Index}, menu " +
                    $"matches {InstalledOn == ui && ui != null})");
            }

            return;
        }

        _nextPoll = Time.unscaledTime + PollSeconds;
        try
        {
            string outcome = Refresh(ui);
            if (RuleLog.IsOn())
            {
                ModLog.Every("CargoTab.Tick", RuleLog.StatusSeconds, "CargoTab.Tick: " + outcome);
            }
        }
        catch (Exception e)
        {
            ModLog.Error("Cargos tab refresh failed" + " | " + e);
        }
    }

    /// <summary>
    ///     Rebuilds the grid when the Cargos tab is open and the held cargos changed; returns what happened.
    /// </summary>
    private static string Refresh(BuildUi ui)
    {
        bool open = F_CurrentList != null && Convert.ToInt32(F_CurrentList.GetValue(ui)) == Index;
        Player player = open ? Player.m_localPlayer : null;
        string sig = player != null ? Signature(CargoPieceNames(player.GetInventory())) : LastSignature;
        bool changed = sig != LastSignature;
        if (changed)
        {
            ModLog.Verbose("Cargos tab: inventory cargos changed ('" + LastSignature + "' -> '" + sig +
                           "'), rebuilding the grid.");
            LastSignature = sig;
            // rebuilds the grid via CargoPieceList (which also stores the new signature)
            CargoTabInstaller.UpdatePieceButtons(ui);
        }

        string outcome = $"tab open {open}, player {player != null}, cargos changed {changed}";
        ModLog.Verbose("CargoTab.Refresh: " + outcome);
        return outcome;
    }
}
