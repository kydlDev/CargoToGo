// PackPlan.cs - the game-free rules of a cargo: splitting a requirement over the sources.

using System;
using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Domain;

/// <summary>
///     The rules of a cargo that need no game: how a requirement is split over the sources in order, and how cargo
///     prefab names relate to piece prefab names. Kept free of Unity / Valheim types so unit tests cover it.
/// </summary>
internal static class PackPlan
{
    /// <summary>
    ///     Splits <paramref name="wanted" /> over sources in order. available[i] is what source i can hand over.
    ///     Result[i] is what to take from source i: never more than it has, earlier sources first, sum = min(wanted,
    ///     total available). Negative counts count as 0; wanted &lt;= 0 takes nothing.
    /// </summary>
    internal static int[] Allocate(int[] available, int wanted)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackPlan.Allocate", RuleLog.StatusSeconds,
                $"PackPlan.Allocate(available={available}, wanted={wanted})");
        }

        if (available == null)
        {
            int[] allocate = new int[0];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("PackPlan.Allocate:16", RuleLog.StatusSeconds,
                    $"PackPlan.Allocate: returns {allocate} (line 16)");
            }

            return allocate;
        }

        int[] take = new int[available.Length];
        int left = wanted;
        // Stryker disable once Equality : with left == 0 the loop body takes 0 from every source, same result
        // (equivalent mutant)
        for (int i = 0; i < available.Length && left > 0; i++)
        {
            int n = Math.Min(left, Math.Max(0, available[i]));
            take[i] = n;
            left -= n;
        }

        {
            int[] allocateResult = take;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("PackPlan.Allocate:26", RuleLog.StatusSeconds,
                    $"PackPlan.Allocate: returns {allocateResult} (line 26)");
            }

            return allocateResult;
        }
    }

    /// <summary>
    ///     True when the sources together hold at least <paramref name="wanted" />. wanted &lt;= 0 is always covered.
    /// </summary>
    internal static bool Covers(int[] available, int wanted)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackPlan.Covers", RuleLog.StatusSeconds,
                $"PackPlan.Covers(available={available}, wanted={wanted})");
        }

        bool covered = wanted <= 0 || (available != null && ReachesWanted(available, wanted));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackPlan.Covers:result", RuleLog.StatusSeconds,
                $"PackPlan.Covers: returns {covered} - inputs (available={available}, wanted={wanted}, " +
                $"nothing wanted {wanted <= 0}, no sources {available == null})");
        }

        return covered;
    }

    /// <summary>True when the positive amounts of <paramref name="available" /> add up to wanted.</summary>
    private static bool ReachesWanted(int[] available, int wanted)
    {
        long sum = 0;
        foreach (int a in available)
        {
            // Stryker disable once Equality : adding a == 0 changes nothing (equivalent mutant)
            if (a > 0)
            {
                sum += a;
            }
        }

        bool reached = sum >= wanted;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackPlan.ReachesWanted", RuleLog.StatusSeconds,
                $"PackPlan.ReachesWanted: returns {reached} - sum {sum}, wanted {wanted}, sources {available.Length}");
        }

        return reached;
    }

    /// <summary>
    ///     How much of a requirement could not be taken: wanted minus what was really removed (never negative).
    /// </summary>
    internal static int Shortfall(int wanted, int[] took)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PackPlan.Shortfall", RuleLog.StatusSeconds,
                $"PackPlan.Shortfall(wanted={wanted}, took={took})");
        }

        long sum = 0;
        // Stryker disable once Equality : adding t == 0 changes nothing (equivalent mutant)
        if (took != null)
        {
            foreach (int t in took)
            {
                if (t > 0)
                {
                    sum += t;
                }
            }
        }

        {
            int shortfall = (int)Math.Max(0, wanted - sum);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("PackPlan.Shortfall:52", RuleLog.StatusSeconds,
                    $"PackPlan.Shortfall: returns {shortfall} (line 52)");
            }

            return shortfall;
        }
    }
}

/// <summary>
///     Cargo item prefabs are named CC_Cargo_[piece prefab]; the item's display name is "Cargo: [piece name]".
/// </summary>
internal static class CargoNames
{
    internal const string PrefabPrefix = "CC_Cargo_";
    internal const string NamePrefix = "Cargo: ";

    /// <summary>The cargo item prefab name for a piece prefab name.</summary>
    internal static string CargoFor(string piecePrefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"CargoNames.CargoFor(piecePrefab={piecePrefab})");
        }

        {
            string cargoFor = PrefabPrefix + piecePrefab;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"CargoNames.CargoFor: returns {cargoFor} (line 66)");
            }

            return cargoFor;
        }
    }

    /// <summary>
    ///     True for a name that is a cargo prefab of some piece (the prefix alone, with no piece, is not).
    /// </summary>
    internal static bool IsCargo(string prefabName)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoNames.IsCargo", RuleLog.StatusSeconds, $"CargoNames.IsCargo(prefabName={prefabName})");
        }

        {
            bool isCargo = prefabName != null && prefabName.Length > PrefabPrefix.Length &&
                                prefabName.StartsWith(PrefabPrefix, StringComparison.Ordinal);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CargoNames.IsCargo:73", RuleLog.StatusSeconds,
                    $"CargoNames.IsCargo: returns {isCargo} (line 73)");
            }

            return isCargo;
        }
    }

    /// <summary>The piece prefab a cargo prefab name stands for, or null when the name is not a cargo.</summary>
    internal static string PieceOf(string cargoPrefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoNames.PieceOf", RuleLog.StatusSeconds,
                $"CargoNames.PieceOf(cargoPrefab={cargoPrefab})");
        }

        {
            string pieceOf = IsCargo(cargoPrefab) ? cargoPrefab.Substring(PrefabPrefix.Length) : null;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("CargoNames.PieceOf:80", RuleLog.StatusSeconds,
                    $"CargoNames.PieceOf: returns {pieceOf} (line 80)");
            }

            return pieceOf;
        }
    }
}
