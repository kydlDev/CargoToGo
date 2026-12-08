// CargoFactory.cs - creates one cargo item prefab per buildable piece.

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
using Object = UnityEngine.Object;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Creates one cargo item prefab per buildable piece (CC_Cargo_[piece prefab]). The contents of a cargo are
///     implicit: exactly the piece's m_resources. Lookups of the registered cargos are in CargoLookup.
/// </summary>
internal static class CargoFactory
{
    internal const string PrefabPrefix = CargoNames.PrefabPrefix;
    internal const string NamePrefix = CargoNames.NamePrefix;
    private const string CrateName = "CargoCrate";
    private const string StoneName = "Stone";
    private static GameObject _holder;
    private static int RestrictedCount; // cargos created in the current Ensure() pass that can't go through portals

    private static GameObject Holder()
    {
        bool made = _holder == null;
        if (made)
        {
            _holder = new GameObject("CargoToGoPrefabs");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.Holder", RuleLog.StatusSeconds,
                $"CargoFactory.Holder: returns {_holder} - newly made={made}");
        }

        return _holder;
    }

    /// <summary>
    ///     Registers a cargo item for every piece of every build tool that has none yet; refreshes the portal flag of
    ///     the cargos an earlier pass registered.
    /// </summary>
    internal static void Ensure(ObjectDB db)
    {
        if (db == null || db.m_items == null || db.m_items.Count == 0)
        {
            ModLog.Verbose($"CargoFactory.Ensure: nothing to do, the ObjectDB has no items yet - db={db}");
            return;
        }

        CargoScan scan = Scan(db);
        if (scan.BasePrefab == null)
        {
            ModLog.Error($"CargoFactory.Ensure: neither '{CrateName}' nor '{StoneName}' found in the ObjectDB - " +
                         $"cargos seen={scan.ExistingCargo.Count}; no cargo items were registered.");
            return;
        }

        RestrictedCount = 0;
        int added = 0;
        foreach (GameObject go in db.m_items.ToArray())
        {
            PieceTable table = CargoLookup.TableOf(go);
            if (table != null)
            {
                added += RegisterTable(db, table, scan);
            }
        }

        FinishRegistration(db, added, scan.BasePrefab.name);
    }

    /// <summary>The names already in the ObjectDB, the cargos of earlier passes and the prefab cargos clone.</summary>
    private static CargoScan Scan(ObjectDB db)
    {
        var scan = new CargoScan();
        GameObject crate = null, stone = null;
        foreach (GameObject go in db.m_items)
        {
            if (go == null)
            {
                continue;
            }

            scan.Existing.Add(go.name);
            switch (go.name)
            {
                case CrateName:
                    crate = go;
                    break;
                case StoneName:
                    stone = go;
                    break;
                default:
                    if (CargoNames.IsCargo(go.name))
                    {
                        scan.ExistingCargo[go.name] = go;
                    }

                    break;
            }
        }

        // The cart crate is a world object, not an inventory item: in vanilla the base is the Stone item.
        scan.BasePrefab = crate != null ? crate : stone;
        ModLog.Verbose($"CargoFactory.Scan: base={scan.BasePrefab}, items={scan.Existing.Count}, " +
                       $"earlier cargos={scan.ExistingCargo.Count}, crate item found={crate != null}");
        return scan;
    }

    private static int RegisterTable(ObjectDB db, PieceTable table, CargoScan scan)
    {
        int added = 0;
        foreach (GameObject pg in table.m_pieces)
        {
            if (RegisterPiece(db, pg, scan))
            {
                added++;
            }
        }

        ModLog.Verbose($"CargoFactory.RegisterTable: returns {added} new cargos - table={table}, " +
                       $"pieces={table.m_pieces.Count}");
        return added;
    }

    /// <summary>True when a NEW cargo was registered for the piece prefab <paramref name="pg" />.</summary>
    private static bool RegisterPiece(ObjectDB db, GameObject pg, CargoScan scan)
    {
        Piece piece = pg != null ? pg.GetComponent<Piece>() : null;
        bool packable = Packable(piece);
        string cname = packable ? PrefabPrefix + Utils.GetPrefabName(pg) : null;
        bool isNew = packable && scan.Existing.Add(cname);
        if (packable && !isNew)
        {
            RefreshKnown(scan, cname, piece);
        }

        bool made = isNew && TryCreate(db, scan.BasePrefab, cname, piece);
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.RegisterPiece", RuleLog.StatusSeconds,
                $"CargoFactory.RegisterPiece: returns {made} - piece={pg}, packable={packable}, new={isNew}");
        }

        return made;
    }

    /// <summary>A piece with an icon and at least one material gets a cargo.</summary>
    private static bool Packable(Piece piece)
    {
        bool packable = piece != null && piece.m_icon != null && piece.m_resources != null &&
                        piece.m_resources.Length > 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.Packable", RuleLog.StatusSeconds,
                $"CargoFactory.Packable: returns {packable} - piece={piece}");
        }

        return packable;
    }

    /// <summary>
    ///     A cargo an earlier pass registered: make sure its portal flag matches the materials as they are now.
    /// </summary>
    private static void RefreshKnown(CargoScan scan, string cname, Piece piece)
    {
        GameObject known;
        ItemDrop kd = scan.ExistingCargo.TryGetValue(cname, out known) && known != null
            ? known.GetComponent<ItemDrop>()
            : null;
        if (kd != null)
        {
            kd.m_itemData.m_shared.m_teleportable = ContentsTeleportable(piece, out _);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.RefreshKnown", RuleLog.StatusSeconds,
                $"CargoFactory.RefreshKnown: cname={cname}, known item={kd != null}, " +
                $"teleportable={kd != null && kd.m_itemData.m_shared.m_teleportable}");
        }
    }

    private static bool TryCreate(ObjectDB db, GameObject basePrefab, string cname, Piece piece)
    {
        bool made;
        try
        {
            made = Create(db, basePrefab, cname, piece);
        }
        catch (Exception e)
        {
            ModLog.Error($"CargoFactory.TryCreate: failed to create cargo - cname={cname}, " +
                         $"type={e.GetType().FullName}, message={e.Message}; this piece gets no cargo | {e}");
            made = false;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.TryCreate", RuleLog.StatusSeconds,
                $"CargoFactory.TryCreate: returns {made} - cname={cname}");
        }

        return made;
    }

    private static void FinishRegistration(ObjectDB db, int added, string baseName)
    {
        if (added == 0)
        {
            ModLog.Verbose($"CargoFactory.Ensure: no new cargo items - base={baseName}");
            return;
        }

        MethodInfo upd = AccessTools.Method(typeof(ObjectDB), "UpdateRegisters");
        if (upd == null)
        {
            ModLog.Error($"ObjectDB.UpdateRegisters not found; {added} new cargo items may not be resolvable.");
        }
        else
        {
            upd.Invoke(db, null);
        }

        ModLog.Info($"Registered {added} new cargo items in ObjectDB (cloned from '{baseName}'); " +
                    $"{RestrictedCount} of them contain materials that can't pass through portals.");
    }

    private static bool Create(ObjectDB db, GameObject basePrefab, string cname, Piece piece)
    {
        GameObject clone = Object.Instantiate(basePrefab, Holder().transform);
        clone.name = cname;
        ItemDrop drop = clone.GetComponent<ItemDrop>();
        if (drop == null)
        {
            ModLog.Warn("Base prefab has no ItemDrop; skipped '" + cname + "'");
            Object.Destroy(clone);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CargoFactory.Create:noItemDrop", RuleLog.StatusSeconds,
                    $"CargoFactory.Create: '{cname}' not made, base prefab {basePrefab?.name} has no ItemDrop");
            }

            return false;
        }

        ItemDrop.ItemData.SharedData sd = drop.m_itemData.m_shared;
        var desc = new StringBuilder(
            "Sealed materials for building this piece. They can only be used for that.\nCtrl+Alt+Right-click " +
            "destroys the cargo and returns the materials.\n");
        float weight = 0f;
        foreach (Piece.Requirement r in piece.m_resources)
        {
            if (r.m_resItem == null || r.m_amount <= 0)
            {
                continue;
            }

            weight += r.m_amount * r.m_resItem.m_itemData.m_shared.m_weight;
            desc.Append("\n").Append(r.m_amount).Append("x ").Append(r.m_resItem.m_itemData.m_shared.m_name);
        }

        // Portal rules: a cargo is exactly as teleportable as the materials inside it (ores, ingots, ... are not). The
        // world modifiers (TeleportAll / NoPortals) are applied by vanilla Inventory.IsTeleportable on top of this
        // flag.
        string blocker;
        bool teleportable = ContentsTeleportable(piece, out blocker);
        if (!teleportable)
        {
            desc.Append(
                "\n\nContains materials that can't pass through portals (unless the world's portal rules allow " +
                "everything).");
            RestrictedCount++;
            ModLog.Verbose("Cargo '" + cname + "' is portal-restricted: contains '" + blocker + "'.");
        }

        sd.m_name = NamePrefix + piece.m_name;
        sd.m_description = desc.ToString();
        sd.m_itemType = ItemDrop.ItemData.ItemType.Material;
        sd.m_icons = new[] { piece.m_icon };
        sd.m_variants = 0;
        sd.m_maxStackSize = StackRules.StackSize(ModSettings.CargoStackSize.Value);
        sd.m_autoStack = false;
        sd.m_maxQuality = 1;
        sd.m_weight = weight * ModSettings.WeightMultiplier.Value;
        sd.m_teleportable = teleportable;
        sd.m_questItem = false;
        sd.m_dlc = "";
        sd.m_value = 0;
        sd.m_equipStatusEffect = null;
        sd.m_movementModifier = 0f;
        sd.m_useDurability = false;
        sd.m_canBeReparied = false;
        drop.m_itemData.m_dropPrefab = clone;
        db.m_items.Add(clone);
        bool registered = db.m_items.Contains(clone);
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.Create", RuleLog.StatusSeconds,
                $"CargoFactory.Create: returns {registered} - cname={cname}, piece={piece}, weight={sd.m_weight}, " +
                $"teleportable={teleportable}");
        }

        return registered;
    }

    // ---------- portal rules ----------
    /// <summary>
    ///     True only if every material of the piece is itself teleportable (vanilla m_teleportable flag). Metal ores /
    ///     ingots / scrap etc. are not, so a cargo holding them isn't either. Follows modded items too, because it
    ///     reads the live flag instead of a hard-coded list. Unknown piece -> false (fail closed).
    /// </summary>
    internal static bool ContentsTeleportable(Piece piece, out string blocker)
    {
        blocker = piece == null || piece.m_resources == null
            ? "(unknown contents)"
            : FirstNonTeleportable(piece.m_resources);
        bool teleportable = blocker == null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.ContentsTeleportable", RuleLog.StatusSeconds,
                $"CargoFactory.ContentsTeleportable: returns {teleportable} - piece={piece}, " +
                $"blocker={blocker ?? "<none>"}");
        }

        return teleportable;
    }

    /// <summary>The name of the first material that can't pass through portals; null when all of them can.</summary>
    private static string FirstNonTeleportable(Piece.Requirement[] resources)
    {
        string blocker = null;
        foreach (Piece.Requirement r in resources)
        {
            ItemDrop.ItemData.SharedData sd =
                r.m_resItem != null && r.m_amount > 0 ? r.m_resItem.m_itemData.m_shared : null;
            if (sd != null && !sd.m_teleportable)
            {
                blocker = sd.m_name;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoFactory.FirstNonTeleportable", RuleLog.StatusSeconds,
                $"CargoFactory.FirstNonTeleportable: returns {blocker ?? "<none>"} - materials={resources.Length}");
        }

        return blocker;
    }

    /// <summary>
    ///     Re-evaluates one cargo's flag from what is inside it right now. Called right before vanilla checks
    ///     Inventory.IsTeleportable, so changes made to material flags by other mods after our registration still
    ///     count. The ItemData.m_shared object is shared with the cargo prefab, so this also fixes the tooltip.
    /// </summary>
    internal static void RefreshTeleportable(ItemDrop.ItemData cargo)
    {
        string blocker;
        Piece piece = CargoLookup.PrefabPieceOf(cargo);
        bool ok = ContentsTeleportable(piece, out blocker);
        if (cargo.m_shared.m_teleportable != ok)
        {
            ModLog.Verbose("Cargo '" + cargo.m_dropPrefab.name + "' teleportable " + cargo.m_shared.m_teleportable +
                           " -> " + ok + (ok ? "" : " (contains '" + blocker + "')"));
        }

        cargo.m_shared.m_teleportable = ok;
    }

    /// <summary>What Scan found in the ObjectDB before a registration pass.</summary>
    private sealed class CargoScan
    {
        internal HashSet<string> Existing { get; } = new();
        internal Dictionary<string, GameObject> ExistingCargo { get; } = new();
        internal GameObject BasePrefab { get; set; }
    }
}
