// CargoSlots.cs - room for a cargo in an inventory and taking one cargo off a stack.

using CargoToGo.Features.Packing.Domain;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Cargos of the same piece stack (2.0.3): a new cargo fits into an empty slot or onto a stack of the same cargo,
///     and using / unpacking / rolling back takes ONE cargo off its stack. Reads the inventory and asks StackRules.
/// </summary>
internal static class CargoSlots
{
    /// <summary>True when one more cargo of <paramref name="cargoPrefab" /> fits into the inventory.</summary>
    internal static bool HasRoomFor(Inventory inv, GameObject cargoPrefab)
    {
        bool emptySlot = inv.HaveEmptySlot();
        int free = 0;
        ItemDrop drop = cargoPrefab != null ? cargoPrefab.GetComponent<ItemDrop>() : null;
        if (drop != null)
        {
            string name = drop.m_itemData.m_shared.m_name;
            int size = drop.m_itemData.m_shared.m_maxStackSize;
            foreach (ItemDrop.ItemData it in inv.GetAllItems())
            {
                if (it.m_shared.m_name == name)
                {
                    free += StackRules.FreeIn(it.m_stack, size);
                }
            }
        }

        bool room = StackRules.HasRoom(emptySlot, free);
        ModLog.Verbose($"CargoSlots.HasRoomFor: returns {room} - cargo={cargoPrefab}, emptySlot={emptySlot}, " +
                       $"free in matching stacks={free}");
        return room;
    }

    /// <summary>
    ///     Takes one cargo named <paramref name="sharedName" /> off its stack (the whole item when it is the last one).
    ///     False when the inventory holds none.
    /// </summary>
    internal static bool RemoveOne(Inventory inv, string sharedName)
    {
        ItemDrop.ItemData found = null;
        foreach (ItemDrop.ItemData it in inv.GetAllItems())
        {
            if (it.m_shared.m_name == sharedName)
            {
                found = it;
                break;
            }
        }

        bool removed = found != null && inv.RemoveOneItem(found);
        ModLog.Verbose($"CargoSlots.RemoveOne: returns {removed} - cargo={sharedName}, found={found != null}");
        return removed;
    }
}
