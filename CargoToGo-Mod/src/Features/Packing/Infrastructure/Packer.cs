// Packer.cs - packs the materials of a piece into a cargo item.

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

internal static class Packer
{
    internal const string BuiltFromCargoKey = "CC_FromCargo";

    private static readonly MethodInfo CheckAccess = AccessTools.Method(typeof(Container), "CheckAccess");
    private static int _cacheFrame = -1;
    private static List<Container> _cache = new();
    private static float _lastPack;

    private static int _sourcesFrame = -1;
    private static List<Source> _sourcesCache = new();

    internal static bool Alt => ZInput.GetKey(KeyCode.LeftAlt, false) || ZInput.GetKey(KeyCode.RightAlt, false) ||
                                ModSettings.AltPad.Held();

    internal static bool Ctrl =>
        ZInput.GetKey(KeyCode.LeftControl, false) || ZInput.GetKey(KeyCode.RightControl, false);

    /// <summary>Ctrl + Alt: the "pack a cargo" modifier (used together with left click).</summary>
    internal static bool PackChord => (Alt && Ctrl) || ModSettings.PackPad.Held();

    internal static void Say(Player p, string text)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.Say", RuleLog.StatusSeconds, $"Packer.Say(p={p}, text={text})");
        }

        p.Message(MessageHud.MessageType.Center, text);
    }

    internal static string PName(Player p)
    {
        string name = p != null ? p.GetPlayerName() : "?";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Packer.PName", RuleLog.StatusSeconds, $"Packer.PName: {name}");
        }

        return name;
    }

    internal static string PrefabOf(ItemDrop r)
    {
        string prefab = Utils.GetPrefabName(r.gameObject);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Packer.PrefabOf", RuleLog.StatusSeconds, $"Packer.PrefabOf: {prefab}");
        }

        return prefab;
    }

    /// <summary>Chests in range that the player may open and nobody is currently using.</summary>
    internal static List<Container> NearbyContainers(Player p)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.NearbyContainers", RuleLog.StatusSeconds, $"Packer.NearbyContainers(p={p})");
        }

        if (_cacheFrame == Time.frameCount)
        {
            List<Container> returnedAt41 = _cache;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.NearbyContainers:41", RuleLog.StatusSeconds,
                    $"Packer.NearbyContainers: returns {returnedAt41} (line 41)");
            }

            return returnedAt41;
        }

        _cacheFrame = Time.frameCount;
        _cache = new List<Container>();
        if (!ModSettings.PullFromContainers.Value)
        {
            List<Container> returnedAt44 = _cache;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.NearbyContainers:44", RuleLog.StatusSeconds,
                    $"Packer.NearbyContainers: returns {returnedAt44} (line 44)");
            }

            return returnedAt44;
        }

        float range = ModSettings.ContainerRange.Value;
        if (range <= 0f)
        {
            List<Container> returnedAt46 = _cache;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.NearbyContainers:46", RuleLog.StatusSeconds,
                    $"Packer.NearbyContainers: returns {returnedAt46} (line 46)");
            }

            return returnedAt46;
        } // 0 = CargoToGo's own radius search is off (AzuCraftyBoxes may still supply chests)

        var seen = new HashSet<Container>();
        foreach (Collider col in Physics.OverlapSphere(p.transform.position, range))
        {
            Container c = col.GetComponentInParent<Container>();
            if (c == null || !seen.Add(c))
            {
                continue;
            }

            if (c.GetComponent<TombStone>() != null)
            {
                continue;
            }

            ZNetView nv = c.GetComponent<ZNetView>();
            if (nv == null || !nv.IsValid() || c.GetInventory() == null)
            {
                continue;
            }

            if (c.IsInUse())
            {
                continue;
            }

            if (CheckAccess != null && !(bool)CheckAccess.Invoke(c, new object[] { p.GetPlayerID() }))
            {
                continue;
            }

            _cache.Add(c);
        }

        {
            List<Container> returnedAt59 = _cache;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.NearbyContainers:59", RuleLog.StatusSeconds,
                    $"Packer.NearbyContainers: returns {returnedAt59} (line 59)");
            }

            return returnedAt59;
        }
    }

    /// <summary>
    ///     Everything a cargo may take materials from, in the order they are used: chests (CargoToGo's own radius
    ///     first, then whatever AzuCraftyBoxes reaches) and the player's inventory. Cached per frame because CanPack
    ///     runs every frame while the pack chord is held.
    /// </summary>
    private static List<Source> Sources(Player p)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.Sources", RuleLog.StatusSeconds, $"Packer.Sources(p={p})");
        }

        if (_sourcesFrame == Time.frameCount)
        {
            List<Source> returnedAt71 = _sourcesCache;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.Sources:71", RuleLog.StatusSeconds,
                    $"Packer.Sources: returns {returnedAt71} (line 71)");
            }

            return returnedAt71;
        }

        _sourcesFrame = Time.frameCount;

        var chests = new List<Source>();
        var covered = new HashSet<Inventory>();
        foreach (Container c in NearbyContainers(p))
        {
            Inventory inv = c.GetInventory();
            covered.Add(inv);
            chests.Add(new InventorySource(inv, c));
        }

        if (ModSettings.PullFromContainers.Value && AzuCompat.Active)
        {
            chests.AddRange(AzuBridge.Collect(p, covered));
        }

        var list = new List<Source>();
        var mine = new InventorySource(p.GetInventory(), null);
        if (!ModSettings.ContainersFirst.Value)
        {
            list.Add(mine);
        }

        list.AddRange(chests);
        if (ModSettings.ContainersFirst.Value)
        {
            list.Add(mine);
        }

        _sourcesCache = list;
        {
            List<Source> returnedAt91 = list;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.Sources:91", RuleLog.StatusSeconds,
                    $"Packer.Sources: returns {returnedAt91} (line 91)");
            }

            return returnedAt91;
        }
    }

    // ---------- cost rules (mirrors vanilla Player.UpdatePlacement / Piece.DropResources) ----------
    /// <summary>
    ///     The piece's free-build WORLD key is set (NoBuildCost, or NoCraftCost for crafting-station type pieces).
    ///     Vanilla then needs no materials, consumes none, and Piece.DropResources refunds none.
    /// </summary>
    internal static bool FreeKeyActive(Piece piece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.FreeKeyActive", RuleLog.StatusSeconds, $"Packer.FreeKeyActive(piece={piece})");
        }

        ZoneSystem zs = ZoneSystem.instance;
        {
            bool returnedAt101 = zs != null && piece != null && zs.GetGlobalKey(piece.FreeBuildKey());
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.FreeKeyActive:101", RuleLog.StatusSeconds,
                    $"Packer.FreeKeyActive: returns {returnedAt101} (line 101)");
            }

            return returnedAt101;
        }
    }

    /// <summary>
    ///     Vanilla lets you place a piece when the nocost dev flag is on OR the free-build world key is set.
    /// </summary>
    internal static bool BuildIsFree(Player p, Piece piece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.BuildIsFree", RuleLog.StatusSeconds, $"Packer.BuildIsFree(p={p}, piece={piece})");
        }

        {
            bool returnedAt108 = (p != null && p.NoCostCheat()) || FreeKeyActive(piece);
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.BuildIsFree:108", RuleLog.StatusSeconds,
                    $"Packer.BuildIsFree: returns {returnedAt108} (line 108)");
            }

            return returnedAt108;
        }
    }

    internal static bool CanPack(Player p, Piece piece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CanPack", RuleLog.StatusSeconds, $"Packer.CanPack(p={p}, piece={piece})");
        }

        if (piece != null && piece.m_resources != null && piece.m_resources.Length > 0 && BuildIsFree(p, piece))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.CanPack:114", RuleLog.StatusSeconds,
                    $"Packer.CanPack: returns true (line 114) - inputs (p={p}, piece={piece})");
            }

            return true;
        }

        string ignored;
        {
            bool returnedAt116 = CheckResources(p, piece, Sources(p), out ignored);
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.CanPack:116", RuleLog.StatusSeconds,
                    $"Packer.CanPack: returns {returnedAt116} (line 116)");
            }

            return returnedAt116;
        }
    }

    private static int[] CountsOf(List<Source> sources, string name, string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CountsOf", RuleLog.StatusSeconds,
                $"Packer.CountsOf(sources={sources}, name={name}, prefab={prefab})");
        }

        int[] counts = new int[sources.Count];
        for (int i = 0; i < counts.Length; i++)
        {
            counts[i] = sources[i].Count(name, prefab);
        }

        {
            int[] returnedAt124 = counts;
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.CountsOf:124", RuleLog.StatusSeconds,
                    $"Packer.CountsOf: returns {returnedAt124} (line 124)");
            }

            return returnedAt124;
        }
    }

    private static bool CheckResources(Player p, Piece piece, List<Source> sources, out string missing)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CheckResources", RuleLog.StatusSeconds,
                $"Packer.CheckResources(p={p}, piece={piece}, sources={sources})");
        }

        missing = null;
        if (piece == null || piece.m_resources == null || piece.m_resources.Length == 0)
        {
            missing = "nothing to pack";
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Packer.CheckResources:131", RuleLog.StatusSeconds,
                        $"Packer.CheckResources: returns false (line 131) - inputs (p={p}, piece={piece}, " +
                        $"sources={sources})");
                }

                return false;
            }
        }

        foreach (Piece.Requirement r in piece.m_resources)
        {
            if (r.m_resItem == null || r.m_amount <= 0)
            {
                continue;
            }

            string name = r.m_resItem.m_itemData.m_shared.m_name;
            string prefab = PrefabOf(r.m_resItem);
            if (!PackPlan.Covers(CountsOf(sources, name, prefab), r.m_amount))
            {
                missing = name;
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("Packer.CheckResources:137", RuleLog.StatusSeconds,
                            $"Packer.CheckResources: returns false (line 137) - inputs (p={p}, piece={piece}, " +
                            $"sources={sources})");
                    }

                    return false;
                }
            }
        }

        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.CheckResources:139", RuleLog.StatusSeconds,
                    $"Packer.CheckResources: returns true (line 139) - inputs (p={p}, piece={piece}, " +
                    $"sources={sources})");
            }

            return true;
        }
    }

    /// <summary>Pulls the piece's materials from chests/inventory into a new cargo in the player's inventory.</summary>
    internal static bool TryPack(Player p, Piece piece)
    {
        try
        {
            if (p == null || piece == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Packer.TryPack:147", RuleLog.StatusSeconds,
                        $"Packer.TryPack: returns false (line 147) - inputs (p={p}, piece={piece})");
                }

                return false;
            }

            if (Time.time - _lastPack < 0.35f)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Packer.TryPack:148", RuleLog.StatusSeconds,
                        $"Packer.TryPack: returns false (line 148) - inputs (p={p}, piece={piece})");
                }

                return false;
            } // held-button repeat guard

            _lastPack = Time.time;
            string pieceName = Utils.GetPrefabName(piece.gameObject);

            GameObject prefab = CargoFactory.GetCargoPrefab(piece);
            if (prefab == null)
            {
                Say(p, Loc.T("cg_cant_pack"));
                ModLog.Warn("Pack refused for '" + pieceName + "' by " + PName(p) +
                            ": no cargo prefab registered for this piece.");
                return false;
            }

            Inventory inv = p.GetInventory();
            if (!inv.HaveEmptySlot())
            {
                Say(p, Loc.T("cg_no_slot"));
                ModLog.Info("Pack refused for '" + pieceName + "' by " + PName(p) + ": inventory has no free slot.");
                return false;
            }

            List<Source> sources = Sources(p);
            // Same rules vanilla uses when placing: nocost flag or free-build world key = no materials needed. The
            // world key also means nothing is consumed; with the nocost flag vanilla still takes whatever you do have.
            bool keyFree = FreeKeyActive(piece);
            bool free = keyFree || p.NoCostCheat();
            string missing = null;
            if (!free && !CheckResources(p, piece, sources, out missing))
            {
                Say(p, Loc.T("cg_missing") + " " + Localization.instance.Localize(missing));
                ModLog.Info("Pack refused for '" + pieceName + "' by " + PName(p) + ": missing material " + missing +
                            ".");
                return false;
            }

            ItemDrop.ItemData cargo = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            cargo.m_dropPrefab = prefab;
            cargo.m_stack = 1;
            cargo.m_quality = 1;
            if (!inv.AddItem(cargo))
            {
                Say(p, Loc.T("cg_no_slot"));
                ModLog.Warn("Pack failed for '" + pieceName + "' by " + PName(p) +
                            ": AddItem(cargo) returned false although a free slot was reported.");
                return false;
            }

            var report = new StringBuilder();
            var taken = new List<KeyValuePair<ItemDrop, int>>(); // what really left the sources, for a rollback
            foreach (Piece.Requirement r in piece.m_resources)
            {
                if (r.m_resItem == null || r.m_amount <= 0)
                {
                    continue;
                }

                string name = r.m_resItem.m_itemData.m_shared.m_name;
                if (keyFree)
                {
                    report.Append(PrefabOf(r.m_resItem)).Append(" x").Append(r.m_amount)
                        .Append(" (free-build world key, nothing consumed); ");
                    continue;
                }

                string itemPrefab = PrefabOf(r.m_resItem);
                int[] plan = PackPlan.Allocate(CountsOf(sources, name, itemPrefab), r.m_amount);
                int[] tookEach = new int[sources.Count];
                int fromChests = 0, fromAzu = 0, fromInv = 0;
                for (int i = 0; i < sources.Count; i++)
                {
                    if (plan[i] <= 0)
                    {
                        continue;
                    }

                    int took = sources[i].Take(name, itemPrefab, plan[i]);
                    tookEach[i] = took;
                    if (took <= 0)
                    {
                        continue;
                    }

                    if (sources[i].Kind == SourceKind.Chest)
                    {
                        fromChests += took;
                    }
                    else if (sources[i].Kind == SourceKind.Azu)
                    {
                        fromAzu += took;
                    }
                    else
                    {
                        fromInv += took;
                    }
                }

                taken.Add(new KeyValuePair<ItemDrop, int>(r.m_resItem, fromChests + fromAzu + fromInv));
                int left = PackPlan.Shortfall(r.m_amount, tookEach);
                if (left > 0 && !free)
                {
                    // Someone emptied a chest between the check and the withdrawal (multiplayer): no cargo from thin
                    // air.
                    ModLog.Error("Pack of '" + pieceName + "': " + left + " of " + itemPrefab +
                                 " could not be removed after the availability check passed; pack rolled back.");
                    inv.RemoveItem(cargo);
                    GiveBack(p, taken);
                    Say(p, Loc.T("cg_missing") + " " + Localization.instance.Localize(name));
                    {
                        if (RuleLog.IsOn())
                        {
                            ModLog.Every("Packer.TryPack:226", RuleLog.StatusSeconds,
                                $"Packer.TryPack: returns false (line 226) - inputs (p={p}, piece={piece})");
                        }

                        return false;
                    }
                }

                report.Append(PrefabOf(r.m_resItem)).Append(" x").Append(r.m_amount)
                    .Append(" (chests ").Append(fromChests).Append(", azu ").Append(fromAzu).Append(", inventory ")
                    .Append(fromInv)
                    .Append(left > 0 ? ", free (nocost) " + left : "").Append("); ");
            }

            if (ModSettings.PackEffects.Value)
            {
                PlayPackEffects(p, piece);
            }

            Say(p, Loc.T("cg_packed") + " " + Localization.instance.Localize(piece.m_name));
            ModLog.Info("Cargo created for '" + pieceName + "' by " + PName(p) + " -> " + report.ToString().TrimEnd());
            return true;
        }
        catch (Exception e)
        {
            ModLog.Error("TryPack threw for player " + PName(p) + " | " + e);
            return false;
        }
    }

    /// <summary>
    ///     Build dust + build sound (the piece's place effect) and the piece's own break effect, at the placement ghost
    ///     if there is one, otherwise just in front of the player.
    /// </summary>
    private static void PlayPackEffects(Player p, Piece piece)
    {
        try
        {
            Vector3 pos = p.transform.position + p.transform.forward * 2f;
            Quaternion rot = p.transform.rotation;
            GameObject ghost = Traverse.Create(p).Field("m_placementGhost").GetValue<GameObject>();
            if (ghost != null && ghost.activeInHierarchy)
            {
                pos = ghost.transform.position;
                rot = ghost.transform.rotation;
            }

            int n = 0;
            if (piece.m_placeEffect != null)
            {
                piece.m_placeEffect.Create(pos, rot);
                n++;
            }

            WearNTear wnt = piece.GetComponent<WearNTear>();
            if (wnt != null && wnt.m_destroyedEffect != null)
            {
                wnt.m_destroyedEffect.Create(pos, rot);
                n++;
            }

            ModLog.Verbose("Played " + n + " pack effect lists at " + pos);
        }
        catch (Exception e)
        {
            ModLog.Warn("Pack effects failed (cargo was still created): " + e.GetType().Name + ": " + e.Message);
        }
    }

    /// <summary>
    ///     Destroying a cargo: the cargo is removed and its materials go back into the inventory (whatever does not fit
    ///     is dropped at the player's feet).
    /// </summary>
    internal static bool Unpack(Player p, ItemDrop.ItemData cargo)
    {
        try
        {
            Piece piece = CargoFactory.PrefabPieceOf(cargo);
            string pieceName = CargoFactory.PieceNameOf(cargo);
            if (piece == null || piece.m_resources == null)
            {
                Say(p, Loc.T("cg_unread"));
                ModLog.Error("Unpack aborted by " + PName(p) + ": piece prefab '" + pieceName +
                             "' not found, cargo kept.");
                return false;
            }

            Inventory inv = p.GetInventory();
            if (!inv.RemoveItem(cargo))
            {
                ModLog.Warn("Unpack aborted by " + PName(p) + ": cargo for '" + pieceName +
                            "' could not be removed from the inventory.");
                return false;
            }

            if (FreeKeyActive(piece))
            {
                // Vanilla Piece.DropResources returns nothing under the free-build world key, so a cargo can't be
                // turned into real materials here either.
                Say(p, Loc.T("cg_unpacked_free"));
                ModLog.Info("Cargo destroyed for '" + pieceName + "' by " + PName(p) +
                            " -> no materials returned (free-build world key is active).");
                return true;
            }

            var report = new StringBuilder();
            bool anyDropped = false;
            foreach (Piece.Requirement r in piece.m_resources)
            {
                if (r.m_resItem == null || r.m_amount <= 0)
                {
                    continue;
                }

                int returned, dropped;
                GiveBack(p, r.m_resItem, r.m_amount, out returned, out dropped);
                if (dropped > 0)
                {
                    anyDropped = true;
                }

                report.Append(PrefabOf(r.m_resItem)).Append(" x").Append(r.m_amount)
                    .Append(" (to inventory ").Append(returned).Append(", dropped ").Append(dropped).Append("); ");
            }

            Say(p, Loc.T(anyDropped ? "cg_unpacked_drop" : "cg_unpacked"));
            ModLog.Info("Cargo destroyed for '" + pieceName + "' by " + PName(p) + " -> materials returned: " +
                        report.ToString().TrimEnd());
            return true;
        }
        catch (Exception e)
        {
            ModLog.Error("Unpack threw for player " + PName(p) + " | " + e);
            return false;
        }
    }

    private static void GiveBack(Player p, List<KeyValuePair<ItemDrop, int>> items)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.GiveBack", RuleLog.StatusSeconds, $"Packer.GiveBack(p={p}, items={items})");
        }

        foreach (KeyValuePair<ItemDrop, int> kv in items)
        {
            if (kv.Value <= 0)
            {
                continue;
            }

            int returned, dropped;
            GiveBack(p, kv.Key, kv.Value, out returned, out dropped);
        }
    }

    /// <summary>
    ///     Puts <paramref name="amount" /> of a material into the inventory in stacks; what does not fit is dropped at
    ///     the player's feet.
    /// </summary>
    private static void GiveBack(Player p, ItemDrop res, int amount, out int returned, out int dropped)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.GiveBack", RuleLog.StatusSeconds,
                $"Packer.GiveBack(p={p}, res={res}, amount={amount})");
        }

        Inventory inv = p.GetInventory();
        Vector3 dropPos = p.transform.position + p.transform.forward * 1.5f + Vector3.up;
        int maxStack = Mathf.Max(1, res.m_itemData.m_shared.m_maxStackSize);
        int left = amount;
        returned = 0;
        dropped = 0;
        while (left > 0)
        {
            int n = Mathf.Min(left, maxStack);
            ItemDrop.ItemData d = res.m_itemData.Clone();
            d.m_dropPrefab = res.gameObject;
            d.m_stack = n;
            d.m_quality = 1;
            d.m_worldLevel = Game.m_worldLevel;
            if (inv.CanAddItem(d, n) && inv.AddItem(d))
            {
                returned += n;
            }
            else
            {
                ItemDrop.DropItem(d, n, dropPos, Quaternion.identity);
                dropped += n;
            }

            left -= n;
        }
    }

    internal static bool IsBuiltFromCargo(Piece piece)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.IsBuiltFromCargo", RuleLog.StatusSeconds, $"Packer.IsBuiltFromCargo(piece={piece})");
        }

        ZNetView nv = piece != null ? piece.GetComponent<ZNetView>() : null;
        {
            bool returnedAt357 = nv != null && nv.IsValid() && nv.GetZDO().GetBool(BuiltFromCargoKey);
            if (RuleLog.IsOn())
            {
                ModLog.Every("Packer.IsBuiltFromCargo:357", RuleLog.StatusSeconds,
                    $"Packer.IsBuiltFromCargo: returns {returnedAt357} (line 357)");
            }

            return returnedAt357;
        }
    }
}
