// TakenMaterial.cs - one material and the amount a pack really took from the sources.

using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>What really left the sources for one material of a pack; given back when the pack is rolled back.</summary>
internal sealed class TakenMaterial
{
    internal TakenMaterial(ItemDrop item, int amount)
    {
        Item = item;
        Amount = amount;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("TakenMaterial", RuleLog.StatusSeconds, $"TakenMaterial: item={item}, amount={amount}");
        }
    }

    internal ItemDrop Item { get; }

    internal int Amount { get; }
}
