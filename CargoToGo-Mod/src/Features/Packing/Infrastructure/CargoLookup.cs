// CargoLookup.cs - finds cargo items, their prefabs and the pieces they stand for.

using System.Collections.Generic;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Read-only lookups around the cargo items CargoFactory registered: is an item a cargo, which piece does it stand
///     for, which cargo prefab belongs to a piece, which cargo of an inventory holds a piece's materials.
/// </summary>
internal static class CargoLookup
{
    private static readonly Dictionary<string, Piece> TablePieces = new();

    internal static bool IsCargo(ItemDrop.ItemData item)
    {
        bool cargo = item != null && item.m_dropPrefab != null && CargoNames.IsCargo(item.m_dropPrefab.name);
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.IsCargo", RuleLog.StatusSeconds,
                $"CargoLookup.IsCargo: returns {cargo} - item={item}");
        }

        return cargo;
    }

    /// <summary>
    ///     Piece prefab name of a cargo item; null when the item is not a cargo (callers check IsCargo first).
    /// </summary>
    internal static string PieceNameOf(ItemDrop.ItemData item)
    {
        string name = item != null && item.m_dropPrefab != null ? CargoNames.PieceOf(item.m_dropPrefab.name) : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.PieceNameOf", RuleLog.StatusSeconds,
                $"CargoLookup.PieceNameOf: returns {name ?? "<none>"} - item={item}");
        }

        return name;
    }

    internal static GameObject GetCargoPrefab(Piece piece)
    {
        GameObject prefab = piece != null && ObjectDB.instance != null
            ? ObjectDB.instance.GetItemPrefab(CargoNames.PrefabPrefix + Utils.GetPrefabName(piece.gameObject))
            : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.GetCargoPrefab", RuleLog.StatusSeconds,
                $"CargoLookup.GetCargoPrefab: returns {prefab} - piece={piece}, objectDb={ObjectDB.instance != null}");
        }

        return prefab;
    }

    internal static ItemDrop.ItemData FindCargoFor(Inventory inv, Piece piece)
    {
        ItemDrop.ItemData found = null;
        if (inv != null && piece != null)
        {
            string want = CargoNames.PrefabPrefix + Utils.GetPrefabName(piece.gameObject);
            found = inv.GetAllItems().Find(it => it.m_dropPrefab != null && it.m_dropPrefab.name == want);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.FindCargoFor", RuleLog.StatusSeconds,
                $"CargoLookup.FindCargoFor: returns {found} - inv={inv}, piece={piece}");
        }

        return found;
    }

    /// <summary>
    ///     The piece a cargo stands for. Looked up in ZNetScene first; pieces that are not networked prefabs (the
    ///     terrain tools raise_v2 / paved_road_v2, ...) are not there, so the hammer's piece tables are searched too.
    ///     Without that fallback those cargos could never be unpacked.
    /// </summary>
    internal static Piece PrefabPieceOf(ItemDrop.ItemData cargo)
    {
        string name = PieceNameOf(cargo);
        GameObject go = name != null && ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
        Piece piece = go != null ? go.GetComponent<Piece>() : null;
        if (piece == null && name != null)
        {
            piece = PieceFromTables(name);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.PrefabPieceOf", RuleLog.StatusSeconds,
                $"CargoLookup.PrefabPieceOf: returns {piece} - cargo={cargo}, name={name ?? "<none>"}, " +
                $"inZNetScene={go != null}");
        }

        return piece;
    }

    /// <summary>The piece named <paramref name="pieceName" /> from the build tools' piece tables (cached).</summary>
    internal static Piece PieceFromTables(string pieceName)
    {
        Piece found;
        bool cached = TablePieces.TryGetValue(pieceName, out found) && found != null;
        if (!cached)
        {
            found = SearchTables(pieceName);
            if (found != null)
            {
                TablePieces[pieceName] = found;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.PieceFromTables", RuleLog.StatusSeconds,
                $"CargoLookup.PieceFromTables: returns {found} - pieceName={pieceName}, cached={cached}");
        }

        return found;
    }

    /// <summary>
    ///     The build-piece table an item carries (hammer, hoe, cultivator, ...); null for every other item.
    /// </summary>
    internal static PieceTable TableOf(GameObject item)
    {
        ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
        PieceTable table = drop != null ? drop.m_itemData.m_shared.m_buildPieces : null;
        PieceTable usable = table != null && table.m_pieces != null ? table : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.TableOf", RuleLog.StatusSeconds,
                $"CargoLookup.TableOf: returns {usable} - item={item}");
        }

        return usable;
    }

    private static Piece SearchTables(string pieceName)
    {
        ObjectDB db = ObjectDB.instance;
        Piece found = null;
        if (db != null && db.m_items != null)
        {
            foreach (GameObject item in db.m_items)
            {
                found = FindInTable(TableOf(item), pieceName);
                if (found != null)
                {
                    break;
                }
            }
        }

        ModLog.Verbose($"CargoLookup.SearchTables: returns {found} - pieceName={pieceName}, objectDb={db != null}");
        return found;
    }

    private static Piece FindInTable(PieceTable table, string pieceName)
    {
        Piece found = null;
        if (table != null)
        {
            foreach (GameObject pg in table.m_pieces)
            {
                found = pg != null && Utils.GetPrefabName(pg) == pieceName ? pg.GetComponent<Piece>() : null;
                if (found != null)
                {
                    break;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoLookup.FindInTable", RuleLog.StatusSeconds,
                $"CargoLookup.FindInTable: returns {found} - table={table}, pieceName={pieceName}");
        }

        return found;
    }
}
