// CargoUnpacker.cs - destroys a cargo and gives its materials back to the player.

using System;
using System.Collections.Generic;
using System.Text;
using CargoToGo.Core;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>Turns cargos back into materials: unpacking and the rollback of a failed pack.</summary>
internal static class CargoUnpacker
{
    private const float DropDistance = 1.5f;

    /// <summary>
    ///     Destroying a cargo: the cargo is removed and its materials go back into the inventory (whatever does not fit
    ///     is dropped at the player's feet).
    /// </summary>
    internal static bool Unpack(Player p, ItemDrop.ItemData cargo)
    {
        bool unpacked;
        try
        {
            unpacked = UnpackChecked(p, cargo);
        }
        catch (Exception e)
        {
            ModLog.Error($"Unpack threw for player {Packer.PName(p)} - type={e.GetType().FullName}, " +
                         $"message={e.Message}, cargo={cargo}; the cargo is kept where it was | {e}");
            unpacked = false;
        }

        ModLog.Verbose($"CargoUnpacker.Unpack: returns {unpacked} - p={Packer.PName(p)}, cargo={cargo}");
        return unpacked;
    }

    private static bool UnpackChecked(Player p, ItemDrop.ItemData cargo)
    {
        Piece piece = CargoLookup.PrefabPieceOf(cargo);
        string pieceName = CargoLookup.PieceNameOf(cargo);
        if (piece == null || piece.m_resources == null)
        {
            Packer.Say(p, Loc.T("cg_unread"));
            ModLog.Error("Unpack aborted by " + Packer.PName(p) + ": piece prefab '" + pieceName +
                         "' not found, cargo kept.");
            return false;
        }

        string cargoName = cargo.m_shared.m_name;
        int before = p.GetInventory().CountItems(cargoName);
        if (!p.GetInventory().RemoveOneItem(cargo)) // one cargo of its stack
        {
            ModLog.Warn("Unpack aborted by " + Packer.PName(p) + ": cargo for '" + pieceName +
                        "' could not be removed from the inventory.");
            return false;
        }

        bool free = Packer.FreeKeyActive(piece);
        if (free)
        {
            ReportFree(p, pieceName);
        }
        else
        {
            ReturnMaterials(p, piece, pieceName);
        }

        bool gone = p.GetInventory().CountItems(cargoName) == before - 1;
        ModLog.Verbose($"CargoUnpacker.UnpackChecked: returns {gone} - piece={pieceName}, free={free}, " +
                       $"cargos before={before}");
        return gone;
    }

    /// <summary>
    ///     Vanilla Piece.DropResources returns nothing under the free-build world key, so a cargo can't be turned into
    ///     real materials here either.
    /// </summary>
    private static void ReportFree(Player p, string pieceName)
    {
        Packer.Say(p, Loc.T("cg_unpacked_free"));
        ModLog.Info("Cargo destroyed for '" + pieceName + "' by " + Packer.PName(p) +
                    " -> no materials returned (free-build world key is active).");
    }

    private static void ReturnMaterials(Player p, Piece piece, string pieceName)
    {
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
            anyDropped |= dropped > 0;
            report.Append(Packer.PrefabOf(r.m_resItem)).Append(" x").Append(r.m_amount)
                .Append(" (to inventory ").Append(returned).Append(", dropped ").Append(dropped).Append("); ");
        }

        Packer.Say(p, Loc.T(anyDropped ? "cg_unpacked_drop" : "cg_unpacked"));
        ModLog.Info("Cargo destroyed for '" + pieceName + "' by " + Packer.PName(p) + " -> materials returned: " +
                    report.ToString().TrimEnd());
    }

    /// <summary>Gives back what a failed pack had already taken from the sources.</summary>
    internal static void GiveBack(Player p, List<TakenMaterial> items)
    {
        int given = 0;
        foreach (TakenMaterial m in items)
        {
            if (m.Amount > 0)
            {
                GiveBack(p, m.Item, m.Amount, out _, out _);
                given += m.Amount;
            }
        }

        ModLog.Verbose($"CargoUnpacker.GiveBack: rollback gave back {given} items of {items.Count} materials - " +
                       $"p={Packer.PName(p)}");
    }

    /// <summary>
    ///     Puts <paramref name="amount" /> of a material into the inventory in stacks; what does not fit is dropped at
    ///     the player's feet.
    /// </summary>
    private static void GiveBack(Player p, ItemDrop res, int amount, out int returned, out int dropped)
    {
        Inventory inv = p.GetInventory();
        Vector3 dropPos = p.transform.position + p.transform.forward * DropDistance + Vector3.up;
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

        if (RuleLog.IsOn())
        {
            ModLog.Every("CargoUnpacker.GiveBack", RuleLog.StatusSeconds,
                $"CargoUnpacker.GiveBack: res={res}, amount={amount}, returned={returned}, dropped={dropped}");
        }
    }
}
