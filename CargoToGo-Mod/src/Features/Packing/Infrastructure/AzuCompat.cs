// AzuCompat.cs - the optional AzuCraftyBoxes bridge, safe whether or not that mod is installed.

using System;
using System.Collections.Generic;
using System.Reflection;
using AzuCraftyBoxes;
using AzuCraftyBoxes.IContainers;
using AzuCraftyBoxes.Util;
using AzuCraftyBoxes.Util.Functions;
using BepInEx.Bootstrap;
using CargoToGo.Configuration;
using CargoToGo.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Safe to touch whether or not AzuCraftyBoxes is installed: nothing in this class references Azu types.
/// </summary>
internal static class AzuCompat
{
    internal const string Guid = "Azumatt.AzuCraftyBoxes";
    private static bool? _installed;

    /// <summary>AzuCraftyBoxes is loaded by BepInEx.</summary>
    internal static bool Installed
    {
        get
        {
            if (!_installed.HasValue)
            {
                _installed = Chainloader.PluginInfos.ContainsKey(Guid);
            }

            return _installed.Value;
        }
    }

    /// <summary>Installed AND enabled in CargoToGo's config.</summary>
    internal static bool Active => Installed && ModSettings.UseAzuCraftyBoxes.Value;
}

/// <summary>
///     Everything that touches AzuCraftyBoxes types lives here. Only call into this class when
///     <see cref="AzuCompat.Active" /> is true, and keep Azu types out of every signature that other classes call, so
///     the JIT never needs the Azu assembly when it is not installed.
/// </summary>
internal static class AzuBridge
{
    private static bool _resolved;
    private static bool _lookupFailureLogged;
    private static Func<bool> _shouldPrevent;
    private static Func<int, int> _leaveOne;

    /// <summary>
    ///     The containers AzuCraftyBoxes would pull from right now, using Azu's own range (its "Container Range"
    ///     setting), chest toggles and pull mode. Chests whose inventory is in <paramref name="alreadyCovered" /> are
    ///     skipped because CargoToGo found them itself.
    /// </summary>
    internal static List<Source> Collect(Player p, HashSet<Inventory> alreadyCovered)
    {
        var result = new List<Source>();
        try
        {
            if (p == null || Prevented(p))
            {
                List<Source> returnedAt52 = result;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("AzuBridge.Collect:52", RuleLog.StatusSeconds,
                        $"AzuBridge.Collect: returns {returnedAt52} (line 52)");
                }

                return returnedAt52;
            }

            // Azu returns a shared list that it clears and refills later, so wrap the entries immediately.
            List<IContainer> containers = API.GetNearbyContainers(p, AzuCraftyBoxesPlugin.mRange.Value);
            if (containers == null)
            {
                List<Source> returnedAt56 = result;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("AzuBridge.Collect:56", RuleLog.StatusSeconds,
                        $"AzuBridge.Collect: returns {returnedAt56} (line 56)");
                }

                return returnedAt56;
            }

            foreach (IContainer c in containers)
            {
                if (c == null)
                {
                    continue;
                }

                Inventory inv = c.GetInventory();
                if (inv != null && alreadyCovered.Contains(inv))
                {
                    continue;
                }

                result.Add(new AzuSource(c));
            }
        }
        catch (Exception e)
        {
            if (!_lookupFailureLogged)
            {
                _lookupFailureLogged = true;
                ModLog.Error("AzuCraftyBoxes lookup failed, continuing without it (logged once)" + " | " + e);
            }
        }

        {
            List<Source> returnedAt74 = result;
            if (RuleLog.IsOn())
            {
                ModLog.Every("AzuBridge.Collect:74", RuleLog.StatusSeconds,
                    $"AzuBridge.Collect: returns {returnedAt74} (line 74)");
            }

            return returnedAt74;
        }
    }

    /// <summary>
    ///     Resolves the two Azu internals we mirror (pull on/off gate and "leave one item"). Both are optional.
    /// </summary>
    private static void Resolve()
    {
        if (_resolved)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("AzuBridge.Resolve:80", RuleLog.StatusSeconds,
                    $"AzuBridge.Resolve: already resolved ({_resolved}), nothing to do");
            }

            return;
        }

        _resolved = true;
        try
        {
            MethodInfo prevent = AccessTools.Method(typeof(MiscFunctions), "ShouldPrevent");
            if (prevent != null)
            {
                _shouldPrevent = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), prevent);
            }

            MethodInfo leave = AccessTools.Method(typeof(Boxes), "CheckAndDecrement", new[] { typeof(int) });
            if (leave != null)
            {
                _leaveOne = (Func<int, int>)Delegate.CreateDelegate(typeof(Func<int, int>), leave);
            }
        }
        catch (Exception e)
        {
            ModLog.Warn("Could not hook AzuCraftyBoxes internals, using fallbacks: " + e.GetType().Name + ": " +
                        e.Message);
        }

        ModLog.Info("AzuCraftyBoxes integration ready (pull gate: " +
                    (_shouldPrevent != null ? "Azu ShouldPrevent" : "IsPullingAllowed fallback") +
                    ", leave-one rule: " + (_leaveOne != null ? "mirrored" : "not available") + ").");
    }

    /// <summary>
    ///     True when Azu itself would not pull right now (its mod toggle is off, or the player switched pulling off).
    /// </summary>
    private static bool Prevented(Player p)
    {
        Resolve();
        try
        {
            if (_shouldPrevent != null)
            {
                bool returnedAt104 = _shouldPrevent();
                if (RuleLog.IsOn())
                {
                    ModLog.Every("AzuBridge.Prevented:104", RuleLog.StatusSeconds,
                        $"AzuBridge.Prevented: returns {returnedAt104} (line 104)");
                }

                return returnedAt104;
            }

            {
                bool returnedAt105 = !p.IsPullingAllowed();
                if (RuleLog.IsOn())
                {
                    ModLog.Every("AzuBridge.Prevented:105", RuleLog.StatusSeconds,
                        $"AzuBridge.Prevented: returns {returnedAt105} (line 105)");
                }

                return returnedAt105;
            }
        }
        catch (Exception e)
        {
            ModLog.Verbose(
                "Azu pull gate check failed, treating as 'prevented': " + e.GetType().Name + ": " + e.Message);
            return true;
        }
    }

    /// <summary>Azu's "leave one" option keeps one of each item in every container.</summary>
    private static int LeaveOne(int count)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("AzuBridge.LeaveOne", RuleLog.StatusSeconds, $"AzuBridge.LeaveOne(count={count})");
        }

        Resolve();
        {
            int returnedAt119 = _leaveOne != null ? _leaveOne(count) : count;
            if (RuleLog.IsOn())
            {
                ModLog.Every("AzuBridge.LeaveOne:119", RuleLog.StatusSeconds,
                    $"AzuBridge.LeaveOne: returns {returnedAt119} (line 119)");
            }

            return returnedAt119;
        }
    }

    /// <summary>
    ///     Chests need their ZDO ownership claimed before items are removed (same as CargoToGo does for its own
    ///     chests). Azu's wrapper does not expose the Container, so it is found again through its inventory.
    /// </summary>
    private static void ClaimOwnership(IContainer c)
    {
        if (!(c is VanillaContainer))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("AzuBridge.ClaimOwnership:126", RuleLog.StatusSeconds,
                    $"AzuBridge.ClaimOwnership: returns (line 126) - inputs (c={c})");
            }

            return;
        } // drawers claim ownership themselves, bags live in the player's inventory

        try
        {
            Inventory inv = c.GetInventory();
            if (inv == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("AzuBridge.ClaimOwnership:130", RuleLog.StatusSeconds,
                        $"AzuBridge.ClaimOwnership: returns (line 130) - inputs (c={c})");
                }

                return;
            }

            foreach (Collider col in Physics.OverlapSphere(c.GetPosition(), 3f))
            {
                Container cont = col.GetComponentInParent<Container>();
                if (cont == null || cont.GetInventory() != inv)
                {
                    continue;
                }

                ZNetView nv = cont.GetComponent<ZNetView>();
                if (nv != null && nv.IsValid())
                {
                    nv.ClaimOwnership();
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuBridge.ClaimOwnership:137", RuleLog.StatusSeconds,
                            $"AzuBridge.ClaimOwnership: returns (line 137) - inputs (c={c})");
                    }

                    return;
                }
            }

            ModLog.Verbose("Could not locate the chest at " + c.GetPosition() + " to claim ownership.");
        }
        catch (Exception e)
        {
            ModLog.Verbose("Claiming ownership of an AzuCraftyBoxes chest failed: " + e.GetType().Name + ": " +
                           e.Message);
        }
    }

    /// <summary>
    ///     Holds the IContainer as <c>object</c> on purpose: no Azu type in a field or constructor, so merely loading
    ///     this class (Harmony's PatchAll scans the whole assembly) can never need the Azu assembly.
    /// </summary>
    private sealed class AzuSource : Source
    {
        private readonly object _box;

        internal AzuSource(object container)
        {
            _box = container;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("AzuSource.ctor", RuleLog.StatusSeconds,
                    $"AzuSource: wraps the AzuCraftyBoxes container {container?.GetType().Name}");
            }
        }

        internal override SourceKind Kind => SourceKind.Azu;

        internal override int Count(string sharedName, string itemPrefab)
        {
            try
            {
                var c = (IContainer)_box;
                string containerPrefab = c.GetPrefabName();
                if (string.IsNullOrWhiteSpace(containerPrefab))
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuSource.Count:163", RuleLog.StatusSeconds,
                            $"AzuSource.Count: returns 0 (line 163) - inputs (sharedName={sharedName}, " +
                            $"itemPrefab={itemPrefab})");
                    }

                    return 0;
                }

                // Azu's per-container include/exclude rules (Azumatt.AzuCraftyBoxes.yml).
                if (!API.CanItemBePulled(containerPrefab, itemPrefab))
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuSource.Count:165", RuleLog.StatusSeconds,
                            $"AzuSource.Count: returns 0 (line 165) - inputs (sharedName={sharedName}, " +
                            $"itemPrefab={itemPrefab})");
                    }

                    return 0;
                }

                {
                    int returnedAt166 = Mathf.Max(0, LeaveOne(c.ItemCount(sharedName)));
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuSource.Count:166", RuleLog.StatusSeconds,
                            $"AzuSource.Count: returns {returnedAt166} (line 166)");
                    }

                    return returnedAt166;
                }
            }
            catch (Exception e)
            {
                ModLog.Verbose("Counting in an AzuCraftyBoxes container failed: " + e.GetType().Name + ": " +
                               e.Message);
                return 0;
            }
        }

        internal override int Take(string sharedName, string itemPrefab, int amount)
        {
            try
            {
                var c = (IContainer)_box;
                int take = Mathf.Min(amount, Count(sharedName, itemPrefab));
                if (take <= 0)
                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuSource.Take:181", RuleLog.StatusSeconds,
                            $"AzuSource.Take: returns 0 (line 181) - inputs (sharedName={sharedName}, " +
                            $"itemPrefab={itemPrefab}, amount={amount})");
                    }

                    return 0;
                }

                ClaimOwnership(c);
                // Same call Azu uses when crafting: (item, already removed, wanted) -> total removed so far.
                int removed = c.ProcessContainerInventory(sharedName, 0, take);
                {
                    int returnedAt185 = Mathf.Clamp(removed, 0, take);
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("AzuSource.Take:185", RuleLog.StatusSeconds,
                            $"AzuSource.Take: returns {returnedAt185} (line 185)");
                    }

                    return returnedAt185;
                }
            }
            catch (Exception e)
            {
                ModLog.Error("Taking items from an AzuCraftyBoxes container failed" + " | " + e);
                return 0;
            }
        }
    }
}
