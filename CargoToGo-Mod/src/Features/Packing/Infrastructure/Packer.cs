// Packer.cs - packs the materials of a piece into a cargo item.

using System;
using System.Collections.Generic;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     Packs a piece's materials from chests / inventory into one cargo item (sources: PackSources, unpacking and
///     rollback: CargoUnpacker).
/// </summary>
internal static class Packer
{
    internal const string BuiltFromCargoKey = "CC_FromCargo";

    /// <summary>Held-button repeat guard: a second pack within this time is ignored.</summary>
    private const float RepeatGuardSeconds = 0.35f;

    private const float RepeatLogSeconds = 2f;

    private static float _lastPack;

    internal static bool Alt => ZInput.GetKey(KeyCode.LeftAlt, false) || ZInput.GetKey(KeyCode.RightAlt, false) ||
                                ModSettings.AltPad.Held();

    internal static bool Ctrl =>
        ZInput.GetKey(KeyCode.LeftControl, false) || ZInput.GetKey(KeyCode.RightControl, false);

    /// <summary>Ctrl + Alt: the "pack a cargo" modifier (used together with left click).</summary>
    internal static bool PackChord => (Alt && Ctrl) || ModSettings.PackPad.Held();

    internal static void Say(Player p, string text)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.Say", RuleLog.StatusSeconds, $"Packer.Say(p={p}, text={text})");
        }

        p.Message(MessageHud.MessageType.Center, text);
    }

    internal static string PName(Player p)
    {
        string name = p != null ? p.GetPlayerName() : "?";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Packer.PName", RuleLog.StatusSeconds, $"Packer.PName: {name}");
        }

        return name;
    }

    internal static string PrefabOf(ItemDrop r)
    {
        string prefab = Utils.GetPrefabName(r.gameObject);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("Packer.PrefabOf", RuleLog.StatusSeconds, $"Packer.PrefabOf: {prefab}");
        }

        return prefab;
    }

    // ---------- cost rules (mirrors vanilla Player.UpdatePlacement / Piece.DropResources) ----------
    /// <summary>
    ///     The piece's free-build WORLD key is set (NoBuildCost, or NoCraftCost for crafting-station type pieces).
    ///     Vanilla then needs no materials, consumes none, and Piece.DropResources refunds none.
    /// </summary>
    internal static bool FreeKeyActive(Piece piece)
    {
        ZoneSystem zs = ZoneSystem.instance;
        bool active = zs != null && piece != null && zs.GetGlobalKey(piece.FreeBuildKey());
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.FreeKeyActive", RuleLog.StatusSeconds,
                $"Packer.FreeKeyActive: returns {active} - piece={piece}");
        }

        return active;
    }

    /// <summary>
    ///     Vanilla lets you place a piece when the nocost dev flag is on OR the free-build world key is set.
    /// </summary>
    internal static bool BuildIsFree(Player p, Piece piece)
    {
        bool free = (p != null && p.NoCostCheat()) || FreeKeyActive(piece);
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.BuildIsFree", RuleLog.StatusSeconds,
                $"Packer.BuildIsFree: returns {free} - p={p}, piece={piece}");
        }

        return free;
    }

    internal static bool CanPack(Player p, Piece piece)
    {
        bool hasMaterials = piece != null && piece.m_resources != null && piece.m_resources.Length > 0;
        bool can = (hasMaterials && BuildIsFree(p, piece)) || CheckResources(piece, PackSources.Sources(p), out _);
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CanPack", RuleLog.StatusSeconds,
                $"Packer.CanPack: returns {can} - p={p}, piece={piece}, hasMaterials={hasMaterials}");
        }

        return can;
    }

    private static int[] CountsOf(List<Source> sources, string name, string prefab)
    {
        int[] counts = new int[sources.Count];
        for (int i = 0; i < counts.Length; i++)
        {
            counts[i] = sources[i].Count(name, prefab);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CountsOf", RuleLog.StatusSeconds,
                $"Packer.CountsOf: {counts.Length} sources - name={name}, prefab={prefab}");
        }

        return counts;
    }

    /// <summary>
    ///     True when the sources together hold every material of the piece; else <paramref name="missing" />.
    /// </summary>
    private static bool CheckResources(Piece piece, List<Source> sources, out string missing)
    {
        bool hasMaterials = piece != null && piece.m_resources != null && piece.m_resources.Length > 0;
        missing = hasMaterials ? FirstMissing(piece.m_resources, sources) : "nothing to pack";
        bool covered = missing == null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.CheckResources", RuleLog.StatusSeconds,
                $"Packer.CheckResources: returns {covered} - piece={piece}, sources={sources.Count}, " +
                $"missing={missing ?? "<none>"}");
        }

        return covered;
    }

    /// <summary>The name of the first material the sources can't cover; null when all of them are there.</summary>
    private static string FirstMissing(Piece.Requirement[] resources, List<Source> sources)
    {
        string missing = null;
        foreach (Piece.Requirement r in resources)
        {
            string name = r.m_resItem != null && r.m_amount > 0 ? r.m_resItem.m_itemData.m_shared.m_name : null;
            if (name != null && !PackPlan.Covers(CountsOf(sources, name, PrefabOf(r.m_resItem)), r.m_amount))
            {
                missing = name;
                break;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.FirstMissing", RuleLog.StatusSeconds,
                $"Packer.FirstMissing: returns {missing ?? "<none>"} - materials={resources.Length}");
        }

        return missing;
    }

    /// <summary>Pulls the piece's materials from chests/inventory into a new cargo in the player's inventory.</summary>
    internal static bool TryPack(Player p, Piece piece)
    {
        bool packed;
        try
        {
            packed = PackGuarded(p, piece);
        }
        catch (Exception e)
        {
            ModLog.Error($"TryPack threw for player {PName(p)} - type={e.GetType().FullName}, message={e.Message}, " +
                         $"piece={piece}; no cargo was made | {e}");
            packed = false;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.TryPack", RuleLog.StatusSeconds,
                $"Packer.TryPack: returns {packed} - p={p}, piece={piece}");
        }

        return packed;
    }

    /// <summary>A second pack within the guard time is one click seen twice: ignored, and logged so it shows.</summary>
    private static bool IsRepeat(Player p, Piece piece)
    {
        bool repeat = Time.time - _lastPack < RepeatGuardSeconds;
        if (RuleLog.IsOn() && repeat)
        {
            ModLog.Every("Packer.RepeatGuard", RepeatLogSeconds, "Pack ignored for '" +
                                                                 (piece != null ? piece.name : "<none>") + "' by " +
                                                                 PName(p) + ": second pack within " +
                                                                 RepeatGuardSeconds + " s (one click = one cargo).");
        }

        ModLog.Verbose($"Packer.IsRepeat: returns {repeat} - since last pack={Time.time - _lastPack}");
        return repeat;
    }

    private static bool PackGuarded(Player p, Piece piece)
    {
        bool repeat = IsRepeat(p, piece);
        bool packed = false;
        if (p != null && piece != null && !repeat)
        {
            _lastPack = Time.time;
            var job = new PackJob(p, piece);
            bool ready = HasPrefab(job) && HasSlot(job) && HasMaterials(job);
            packed = ready && AddCargo(job) && Withdraw(job);
            if (packed)
            {
                Finish(job);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.PackGuarded", RuleLog.StatusSeconds,
                $"Packer.PackGuarded: returns {packed} - p={p}, piece={piece}, repeat guard={repeat}");
        }

        return packed;
    }

    private static bool HasPrefab(PackJob job)
    {
        bool ok = job.Prefab != null;
        if (!ok)
        {
            Say(job.Player, Loc.T("cg_cant_pack"));
            ModLog.Warn("Pack refused for '" + job.PieceName + "' by " + PName(job.Player) +
                        ": no cargo prefab registered for this piece.");
        }

        ModLog.Verbose($"Packer.HasPrefab: returns {ok} - piece={job.PieceName}");
        return ok;
    }

    private static bool HasSlot(PackJob job)
    {
        bool ok = CargoSlots.HasRoomFor(job.Inventory, job.Prefab);
        if (!ok)
        {
            Say(job.Player, Loc.T("cg_no_slot"));
            ModLog.Info("Pack refused for '" + job.PieceName + "' by " + PName(job.Player) +
                        ": no free slot and no stack of this cargo with room.");
        }

        ModLog.Verbose($"Packer.HasSlot: returns {ok} - piece={job.PieceName}");
        return ok;
    }

    /// <summary>
    ///     Same rules vanilla uses when placing: nocost flag or free-build world key = no materials needed. The world
    ///     key also means nothing is consumed; with the nocost flag vanilla still takes whatever you do have.
    /// </summary>
    private static bool HasMaterials(PackJob job)
    {
        job.Sources = PackSources.Sources(job.Player);
        job.KeyFree = FreeKeyActive(job.Piece);
        job.Free = job.KeyFree || job.Player.NoCostCheat();
        string missing = null;
        bool ok = job.Free || CheckResources(job.Piece, job.Sources, out missing);
        if (!ok)
        {
            Say(job.Player, Loc.T("cg_missing") + " " + Localization.instance.Localize(missing));
            ModLog.Info("Pack refused for '" + job.PieceName + "' by " + PName(job.Player) + ": missing material " +
                        missing + ".");
        }

        ModLog.Verbose($"Packer.HasMaterials: returns {ok} - piece={job.PieceName}, keyFree={job.KeyFree}, " +
                       $"free={job.Free}, sources={job.Sources.Count}");
        return ok;
    }

    private static bool AddCargo(PackJob job)
    {
        ItemDrop.ItemData cargo = job.Prefab.GetComponent<ItemDrop>().m_itemData.Clone();
        cargo.m_dropPrefab = job.Prefab;
        cargo.m_stack = 1;
        cargo.m_quality = 1;
        bool ok = job.Inventory.AddItem(cargo);
        if (ok)
        {
            job.Cargo = cargo;
        }
        else
        {
            Say(job.Player, Loc.T("cg_no_slot"));
            ModLog.Warn("Pack failed for '" + job.PieceName + "' by " + PName(job.Player) +
                        ": AddItem(cargo) returned false although a free slot was reported.");
        }

        ModLog.Verbose($"Packer.AddCargo: returns {ok} - piece={job.PieceName}");
        return ok;
    }

    /// <summary>
    ///     Takes every material out of the sources; false after a rollback (something vanished meanwhile).
    /// </summary>
    private static bool Withdraw(PackJob job)
    {
        bool ok = true;
        foreach (Piece.Requirement r in job.Piece.m_resources)
        {
            if (r.m_resItem != null && r.m_amount > 0 && !WithdrawOne(job, r))
            {
                ok = false;
                break;
            }
        }

        ModLog.Verbose($"Packer.Withdraw: returns {ok} - piece={job.PieceName}, materials taken={job.Taken.Count}");
        return ok;
    }

    private static bool WithdrawOne(PackJob job, Piece.Requirement r)
    {
        string name = r.m_resItem.m_itemData.m_shared.m_name;
        string itemPrefab = PrefabOf(r.m_resItem);
        bool rolledBack = false;
        if (job.KeyFree)
        {
            job.Report.Append(itemPrefab).Append(" x").Append(r.m_amount)
                .Append(" (free-build world key, nothing consumed); ");
        }
        else
        {
            MaterialWithdrawal w = TakeFromSources(job.Sources, name, itemPrefab, r.m_amount);
            job.Taken.Add(new TakenMaterial(r.m_resItem, w.Total));
            rolledBack = w.Left > 0 && !job.Free;
            if (rolledBack)
            {
                RollBack(job, w.Left, itemPrefab, name);
            }
            else
            {
                job.Report.Append(itemPrefab).Append(" x").Append(r.m_amount)
                    .Append(" (chests ").Append(w.FromChests).Append(", azu ").Append(w.FromAzu)
                    .Append(", inventory ").Append(w.FromInventory)
                    .Append(w.Left > 0 ? ", free (nocost) " + w.Left : "").Append("); ");
            }
        }

        ModLog.Verbose($"Packer.WithdrawOne: returns {!rolledBack} - material={itemPrefab}, amount={r.m_amount}, " +
                       $"keyFree={job.KeyFree}");
        return !rolledBack;
    }

    private static MaterialWithdrawal TakeFromSources(List<Source> sources, string name, string prefab, int amount)
    {
        int[] plan = PackPlan.Allocate(CountsOf(sources, name, prefab), amount);
        int[] tookEach = new int[sources.Count];
        var w = new MaterialWithdrawal();
        for (int i = 0; i < sources.Count; i++)
        {
            if (plan[i] > 0)
            {
                tookEach[i] = sources[i].Take(name, prefab, plan[i]);
                w.Add(sources[i].Kind, Math.Max(0, tookEach[i]));
            }
        }

        w.Left = PackPlan.Shortfall(amount, tookEach);
        ModLog.Verbose($"Packer.TakeFromSources: returns took={w.Total}, left={w.Left} - material={prefab}, " +
                       $"amount={amount}, sources={sources.Count}");
        return w;
    }

    /// <summary>
    ///     Someone emptied a chest between the check and the withdrawal (multiplayer): no cargo from thin air.
    /// </summary>
    private static void RollBack(PackJob job, int left, string itemPrefab, string name)
    {
        ModLog.Error("Pack of '" + job.PieceName + "': " + left + " of " + itemPrefab +
                     " could not be removed after the availability check passed; pack rolled back.");
        CargoSlots.RemoveOne(job.Inventory, job.Cargo.m_shared.m_name); // the cargo may have joined a stack
        CargoUnpacker.GiveBack(job.Player, job.Taken);
        Say(job.Player, Loc.T("cg_missing") + " " + Localization.instance.Localize(name));
    }

    private static void Finish(PackJob job)
    {
        if (ModSettings.PackEffects.Value)
        {
            PackEffects.Play(job.Player, job.Piece);
        }

        Say(job.Player, Loc.T("cg_packed") + " " + Localization.instance.Localize(job.Piece.m_name));
        ModLog.Info("Cargo created for '" + job.PieceName + "' by " + PName(job.Player) + " -> " +
                    job.Report.ToString().TrimEnd());
    }

    internal static bool IsBuiltFromCargo(Piece piece)
    {
        ZNetView nv = piece != null ? piece.GetComponent<ZNetView>() : null;
        bool fromCargo = nv != null && nv.IsValid() && nv.GetZDO().GetBool(BuiltFromCargoKey);
        if (RuleLog.IsOn())
        {
            ModLog.Every("Packer.IsBuiltFromCargo", RuleLog.StatusSeconds,
                $"Packer.IsBuiltFromCargo: returns {fromCargo} - piece={piece}");
        }

        return fromCargo;
    }
}
