// CargoSources.cs - the places a cargo can pull materials from (inventory, chests, AzuCraftyBoxes).

using CargoToGo.Core;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

internal enum SourceKind
{
    Inventory,
    Chest,
    Azu
}

/// <summary>
///     One place a cargo can pull materials from: the player's inventory, a chest found by CargoToGo's own radius
///     search, or a container reached through AzuCraftyBoxes. Nothing in here may reference AzuCraftyBoxes types (it is
///     an optional dependency).
/// </summary>
internal abstract class Source
{
    internal abstract SourceKind Kind { get; }

    /// <summary>How many of the item this source can hand over right now.</summary>
    /// <param name="sharedName">Item shared name, e.g. "$item_wood".</param>
    /// <param name="itemPrefab">Item prefab name, e.g. "Wood".</param>
    internal abstract int Count(string sharedName, string itemPrefab);

    /// <summary>
    ///     Removes up to <paramref name="amount" /> of the item and returns how many were really removed.
    /// </summary>
    internal abstract int Take(string sharedName, string itemPrefab, int amount);
}

/// <summary>The player's own inventory (Cont == null) or a vanilla chest found by CargoToGo itself.</summary>
internal sealed class InventorySource : Source
{
    private readonly Container _cont;
    private readonly Inventory _inv;

    internal InventorySource(Inventory inv, Container cont)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("InventorySource.InventorySource", RuleLog.StatusSeconds,
                $"InventorySource.InventorySource(inv={inv}, cont={cont})");
        }

        _inv = inv;
        _cont = cont;
    }

    internal override SourceKind Kind => _cont != null ? SourceKind.Chest : SourceKind.Inventory;

    internal override int Count(string sharedName, string itemPrefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("InventorySource.Count", RuleLog.StatusSeconds,
                $"InventorySource.Count(sharedName={sharedName}, itemPrefab={itemPrefab})");
        }

        {
            int returnedAt43 = _inv.CountItems(sharedName);
            if (RuleLog.IsOn())
            {
                ModLog.Every("InventorySource.Count:43", RuleLog.StatusSeconds,
                    $"InventorySource.Count: returns {returnedAt43} (line 43)");
            }

            return returnedAt43;
        }
    }

    internal override int Take(string sharedName, string itemPrefab, int amount)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("InventorySource.Take", RuleLog.StatusSeconds,
                $"InventorySource.Take(sharedName={sharedName}, itemPrefab={itemPrefab}, amount={amount})");
        }

        int take = Mathf.Min(amount, _inv.CountItems(sharedName));
        if (take <= 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("InventorySource.Take:50", RuleLog.StatusSeconds,
                    $"InventorySource.Take: returns 0 (line 50) - inputs (sharedName={sharedName}, " +
                    $"itemPrefab={itemPrefab}, amount={amount})");
            }

            return 0;
        }

        if (_cont != null)
        {
            _cont.GetComponent<ZNetView>().ClaimOwnership();
        }

        _inv.RemoveItem(sharedName, take);
        {
            int returnedAt53 = take;
            if (RuleLog.IsOn())
            {
                ModLog.Every("InventorySource.Take:53", RuleLog.StatusSeconds,
                    $"InventorySource.Take: returns {returnedAt53} (line 53)");
            }

            return returnedAt53;
        }
    }
}
