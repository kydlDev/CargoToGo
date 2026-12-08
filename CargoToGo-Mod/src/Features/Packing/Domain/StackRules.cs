// StackRules.cs - the game-free rules of stacking cargos of the same piece in one slot.

using System;
using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Domain;

/// <summary>
///     Cargos of the same piece share a slot (2.0.3, user 2026-12-08). Kept free of Unity / Valheim types so the unit
///     tests cover it; the game code reads the inventory and asks here.
/// </summary>
internal static class StackRules
{
    /// <summary>The highest stack size the setting accepts (a full stack of most materials).</summary>
    internal const int MaxStackSize = 100;

    /// <summary>
    ///     The cargo stack size for a configured value: 1 (no stacking) up to <see cref="MaxStackSize" />.
    /// </summary>
    internal static int StackSize(int configured)
    {
        int size = Math.Min(MaxStackSize, Math.Max(1, configured));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("StackRules.StackSize", RuleLog.StatusSeconds,
                $"StackRules.StackSize: returns {size} - configured={configured}");
        }

        return size;
    }

    /// <summary>
    ///     A new cargo fits when the inventory has an empty slot or a stack of the same cargo with room
    ///     (<paramref name="freeInMatchingStacks" /> = what the stacks of that cargo can still take).
    /// </summary>
    internal static bool HasRoom(bool emptySlot, int freeInMatchingStacks)
    {
        bool room = emptySlot || freeInMatchingStacks > 0;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("StackRules.HasRoom", RuleLog.StatusSeconds,
                $"StackRules.HasRoom: returns {room} - emptySlot={emptySlot}, " +
                $"freeInMatchingStacks={freeInMatchingStacks}");
        }

        return room;
    }

    /// <summary>
    ///     What one stack can still take: its size limit minus what it holds, never below 0 (a stack loaded with more
    ///     than a lowered limit allows takes nothing).
    /// </summary>
    internal static int FreeIn(int stack, int stackSize)
    {
        int result = Math.Max(0, stackSize - stack);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("StackRules.FreeIn", RuleLog.StatusSeconds,
                $"StackRules.FreeIn: returns {result} - stack={stack}, stackSize={stackSize}");
        }

        return result;
    }
}
