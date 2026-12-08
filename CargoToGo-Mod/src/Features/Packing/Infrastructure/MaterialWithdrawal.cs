// MaterialWithdrawal.cs - how much of one material a pack took from each kind of source.

using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     The amounts of one material taken from chests, AzuCraftyBoxes and the inventory, and what is missing.
/// </summary>
internal sealed class MaterialWithdrawal
{
    internal int FromChests { get; private set; }

    internal int FromAzu { get; private set; }

    internal int FromInventory { get; private set; }

    /// <summary>Amount that could not be taken (the plan said it was there).</summary>
    internal int Left { get; set; }

    internal int Total => FromChests + FromAzu + FromInventory;

    internal void Add(SourceKind kind, int took)
    {
        switch (kind)
        {
            case SourceKind.Chest:
                FromChests += took;
                break;
            case SourceKind.Azu:
                FromAzu += took;
                break;
            default:
                FromInventory += took;
                break;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MaterialWithdrawal.Add", RuleLog.StatusSeconds,
                $"MaterialWithdrawal.Add: kind={kind}, took={took}, total={Total}");
        }
    }
}
