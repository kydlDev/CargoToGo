// PackSources.cs - the chests and inventories a cargo may take its materials from.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Finds the material sources of a pack: chests in range the player may open (CargoToGo's own radius search), the
///     chests AzuCraftyBoxes reaches and the player's inventory. Both lists are cached per frame because CanPack runs
///     every frame while the pack chord is held.
/// </summary>
internal static class PackSources
{
    private static readonly MethodInfo CheckAccess = AccessTools.Method(typeof(Container), "CheckAccess");
    private const float SearchSeconds = 0.5f;

    private static readonly List<Container> InReach = new();
    private static readonly HashSet<Container> Seen = new();
    private static float _nextSearch;
    private static float _searchedRange;
    private static int _cacheFrame = -1;
    private static List<Container> _cache = new();
    private static int _sourcesFrame = -1;
    private static List<Source> _sourcesCache = new();

    /// <summary>Chests in range that the player may open and nobody is currently using.</summary>
    internal static List<Container> NearbyContainers(Player p)
    {
        bool cached = _cacheFrame == Time.frameCount;
        if (!cached)
        {
            _cacheFrame = Time.frameCount;
            _cache = ScanContainers(p);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.NearbyContainers", RuleLog.StatusSeconds,
                $"PackSources.NearbyContainers: returns {_cache.Count} chests - p={p}, cached this frame={cached}");
        }

        return _cache;
    }

    /// <summary>
    ///     Everything a cargo may take materials from, in the order they are used: chests (CargoToGo's own radius
    ///     first, then whatever AzuCraftyBoxes reaches) and the player's inventory, before or after the chests as the
    ///     ContainersFirst setting says.
    /// </summary>
    internal static List<Source> Sources(Player p)
    {
        bool cached = _sourcesFrame == Time.frameCount;
        if (!cached)
        {
            _sourcesFrame = Time.frameCount;
            _sourcesCache = CollectSources(p);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.Sources", RuleLog.StatusSeconds,
                $"PackSources.Sources: returns {_sourcesCache.Count} sources - p={p}, cached this frame={cached}");
        }

        return _sourcesCache;
    }

    private static List<Source> CollectSources(Player p)
    {
        var chests = new List<Source>();
        var covered = new HashSet<Inventory>();
        foreach (Container c in NearbyContainers(p))
        {
            Inventory inv = c.GetInventory();
            covered.Add(inv);
            chests.Add(new InventorySource(inv, c));
        }

        if (ModSettings.PullFromContainers.Value && AzuCompat.Active)
        {
            chests.AddRange(AzuBridge.Collect(p, covered));
        }

        bool containersFirst = ModSettings.ContainersFirst.Value;
        var list = new List<Source>(chests.Count + 1);
        var mine = new InventorySource(p.GetInventory(), null);
        if (!containersFirst)
        {
            list.Add(mine);
        }

        list.AddRange(chests);
        if (containersFirst)
        {
            list.Add(mine);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.CollectSources", RuleLog.StatusSeconds,
                $"PackSources.CollectSources: returns {list.Count} sources - own chests={covered.Count}, all " +
                $"chests={chests.Count}, containersFirst={containersFirst}, azu={AzuCompat.Active}");
        }

        return list;
    }

    private static List<Container> ScanContainers(Player p)
    {
        var found = new List<Container>();
        float range = ModSettings.ContainerRange.Value;
        // Range 0 = CargoToGo's own radius search is off (AzuCraftyBoxes may still supply chests).
        bool search = ModSettings.PullFromContainers.Value && range > 0f;
        if (search)
        {
            SearchAround(p.transform.position, range);
            found.AddRange(InReach.Where(c => c != null && Usable(c, p)));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.ScanContainers", RuleLog.StatusSeconds,
                $"PackSources.ScanContainers: returns {found.Count} chests - search={search}, range={range}m");
        }

        return found;
    }

    /// <summary>
    ///     The chests around the player, searched twice a second: a big base has thousands of colliders in range, and
    ///     the list is needed in every frame while the pack buttons are held. Whether a chest may be used is still
    ///     asked every time.
    /// </summary>
    private static void SearchAround(Vector3 middle, float range)
    {
        bool due = Time.time >= _nextSearch || !Mathf.Approximately(range, _searchedRange);
        if (due)
        {
            _nextSearch = Time.time + SearchSeconds;
            _searchedRange = range;
            InReach.Clear();
            Seen.Clear();
            foreach (Collider col in Physics.OverlapSphere(middle, range))
            {
                Container c = col.GetComponentInParent<Container>();
                if (c != null && Seen.Add(c))
                {
                    InReach.Add(c);
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.SearchAround", RuleLog.StatusSeconds,
                $"PackSources.SearchAround: {InReach.Count} chests within {range}m, searched now={due}");
        }
    }

    /// <summary>
    ///     The ZNetView that owns the container's data: its own, or the cart's / ship's one when the container sits on
    ///     a child of the vehicle (Container.Awake reads m_rootObjectOverride the same way). Null when it has none.
    /// </summary>
    internal static ZNetView ViewOf(Container c)
    {
        ZNetView root = c.m_rootObjectOverride;
        ZNetView view = root != null ? root.GetComponent<ZNetView>() : c.GetComponent<ZNetView>();
        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.ViewOf", RuleLog.StatusSeconds,
                $"PackSources.ViewOf: returns {view} - chest={c}, vehicle={root != null}");
        }

        return view;
    }

    /// <summary>Reads the facts of one container in range and asks SourceRules whether it may hand materials.</summary>
    private static bool Usable(Container c, Player p)
    {
        ZNetView nv = ViewOf(c);
        bool networked = nv != null && nv.IsValid() && c.GetInventory() != null;
        Vagon wagon = c.m_wagon;
        // the cart the player is pulling stays open to them (vanilla lets the owner in); anybody else's pull blocks it
        bool vehicleInUse = wagon != null && wagon.InUse() && !wagon.IsAttached(p);
        var facts = new ContainerFacts(networked, c.GetComponent<TombStone>() != null, c.IsInUse(),
            c.m_rootObjectOverride != null, vehicleInUse, networked && HasAccess(c, p));
        bool usable = SourceRules.IsUsable(facts, ModSettings.IncludeVehicles.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.Usable", RuleLog.StatusSeconds,
                $"PackSources.Usable: returns {usable} - chest={c}, {facts.Summary}");
        }

        return usable;
    }

    private static bool HasAccess(Container c, Player p)
    {
        bool access = CheckAccess == null || (bool)CheckAccess.Invoke(c, new object[] { p.GetPlayerID() });
        if (RuleLog.IsOn())
        {
            ModLog.Every("PackSources.HasAccess", RuleLog.StatusSeconds,
                $"PackSources.HasAccess: returns {access} - chest={c}, checkAccess found={CheckAccess != null}");
        }

        return access;
    }
}
