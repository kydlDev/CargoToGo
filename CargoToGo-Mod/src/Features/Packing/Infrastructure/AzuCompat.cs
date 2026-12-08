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
    /// <summary>Radius (m) around an Azu container's position in which its vanilla chest is looked for.</summary>
    private const float ChestSearchRadius = 3f;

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
        string outcome;
        try
        {
            outcome = AddAzuSources(p, alreadyCovered, result);
        }
        catch (Exception e)
        {
            outcome = "lookup failed: " + e.GetType().FullName;
            if (!_lookupFailureLogged)
            {
                _lookupFailureLogged = true;
                ModLog.Error("AzuCraftyBoxes lookup failed, continuing without it (logged once)" + " | " + e);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AzuBridge.Collect:result", RuleLog.StatusSeconds,
                $"AzuBridge.Collect: returns {result.Count} source(s) - {outcome}");
        }

        return result;
    }

    /// <summary>
    ///     Adds the containers Azu would pull from to <paramref name="result" />; returns what happened (for the log).
    /// </summary>
    private static string AddAzuSources(Player p, HashSet<Inventory> alreadyCovered, List<Source> result)
    {
        bool blocked = p == null || Prevented(p);

        // Azu returns a shared list that it clears and refills later, so wrap the entries immediately.
        List<IContainer> containers = blocked ? null : API.GetNearbyContainers(p, AzuCraftyBoxesPlugin.mRange.Value);
        int skipped = 0;
        foreach (IContainer c in containers ?? new List<IContainer>())
        {
            Inventory inv = c?.GetInventory();
            if (c == null || (inv != null && alreadyCovered.Contains(inv)))
            {
                skipped++;
            }
            else
            {
                result.Add(new AzuSource(c));
            }
        }

        string outcome = $"blocked {blocked} (no player or Azu pulling off), container list {containers != null}, " +
                         $"added {result.Count}, skipped {skipped} (null or already found by CargoToGo)";
        if (RuleLog.IsOn())
        {
            ModLog.Every("AzuBridge.AddAzuSources", RuleLog.StatusSeconds, $"AzuBridge.AddAzuSources: {outcome}");
        }

        return outcome;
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
            Container cont = inv != null ? ChestOf(inv, c.GetPosition()) : null;
            ZNetView nv = cont != null ? cont.GetComponent<ZNetView>() : null;
            bool claimed = nv != null && nv.IsValid();
            if (claimed)
            {
                nv.ClaimOwnership();
            }

            ModLog.Verbose($"AzuBridge.ClaimOwnership: chest at {c.GetPosition()} - inventory {inv != null}, " +
                           $"chest found {cont != null}, ownership claimed {claimed}");
        }
        catch (Exception e)
        {
            ModLog.Verbose("Claiming ownership of an AzuCraftyBoxes chest failed: " + e.GetType().Name + ": " +
                           e.Message);
        }
    }

    /// <summary>
    ///     The vanilla chest near <paramref name="at" /> whose inventory is <paramref name="inv" />, or null.
    /// </summary>
    private static Container ChestOf(Inventory inv, Vector3 at)
    {
        Container found = null;
        foreach (Collider col in Physics.OverlapSphere(at, ChestSearchRadius))
        {
            Container cont = col.GetComponentInParent<Container>();
            if (found == null && cont != null && cont.GetInventory() == inv)
            {
                found = cont;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("AzuBridge.ChestOf", RuleLog.StatusSeconds,
                $"AzuBridge.ChestOf: at {at}, radius {ChestSearchRadius} m - found {found != null}");
        }

        return found;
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
