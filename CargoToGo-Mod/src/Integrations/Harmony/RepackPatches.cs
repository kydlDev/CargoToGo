// RepackPatches.cs - Harmony patches that turn a destroyed piece back into a cargo.

using System;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: every Harmony patch lives in src/Integrations/Harmony. ALT + destroy turns a piece back into a
// cargo (feature Repack: [Repack] Enable). ---------------------------------------------------------------- ALT +
// destroy -> back into a cargo
[HarmonyPatch(typeof(Player), "RemovePiece")]
internal static class Player_RemovePiece
{
    internal static Piece Pending { get; set; }
    internal static float PendingTime { get; set; }

    internal static bool Prefix(Player __instance)
    {
        Pending = null;
        bool runVanilla = true;
        try
        {
            Piece piece = RepackCandidate(__instance);
            runVanilla = piece == null || TryArm(__instance, piece);
        }
        catch (Exception e)
        {
            ModLog.Error("RemovePiece hook failed" + " | " + e);
            Pending = null;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RemovePiece.Prefix:end", RuleLog.StatusSeconds,
                $"RemovePiece prefix: removal goes on {runVanilla}, pending repack " +
                $"{(Pending != null ? Pending.name : "-")}");
        }

        return runVanilla;
    }

    /// <summary>
    ///     The hovered piece when this removal is an ALT repack that can make a cargo (feature on, local player, ALT
    ///     held, piece built from a cargo or any piece allowed, a cargo prefab exists); null for a normal removal.
    /// </summary>
    private static Piece RepackCandidate(Player player)
    {
        bool wanted = RepackWanted(player);
        Piece piece = wanted ? player.GetHoveringPiece() : null;
        bool allowed = RepackAllowed(piece);
        bool hasCargo = allowed && CargoLookup.GetCargoPrefab(piece) != null;
        if (allowed && !hasCargo)
        {
            ModLog.Warn("ALT-destroy of '" + Utils.GetPrefabName(piece.gameObject) +
                        "': no cargo prefab exists, using normal destroy.");
        }

        Piece candidate = hasCargo ? piece : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_RemovePiece.RepackCandidate", RuleLog.StatusSeconds,
                $"Player_RemovePiece.RepackCandidate: wanted {wanted}, hovered " +
                $"{(piece != null ? piece.name : "<none>")}, allowed {allowed}, cargo prefab {hasCargo}");
        }

        return candidate;
    }

    /// <summary>The feature is on and the local player removes the piece with ALT held.</summary>
    private static bool RepackWanted(Player player)
    {
        bool switchedOn = ModSettings.On && ModSettings.Repack.Value;
        bool wanted = switchedOn && player == Player.m_localPlayer && Packer.Alt;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_RemovePiece.RepackWanted", RuleLog.StatusSeconds,
                $"Player_RemovePiece.RepackWanted: returns {wanted} - switched on {switchedOn}, player {player}");
        }

        return wanted;
    }

    /// <summary>The piece may be repacked: built from a cargo, or the setting allows any piece.</summary>
    private static bool RepackAllowed(Piece piece)
    {
        bool allowed = piece != null && (Packer.IsBuiltFromCargo(piece) || ModSettings.AltDestroyAnyPiece.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_RemovePiece.RepackAllowed", RuleLog.StatusSeconds,
                $"Player_RemovePiece.RepackAllowed: returns {allowed} - piece {piece}");
        }

        return allowed;
    }

    /// <summary>
    ///     Arms the repack of <paramref name="piece" /> when the player has a free slot for the cargo. Returns whether
    ///     the vanilla removal may run (false = blocked: no slot for the cargo).
    /// </summary>
    private static bool TryArm(Player player, Piece piece)
    {
        bool slotFree = CargoSlots.HasRoomFor(player.GetInventory(), CargoLookup.GetCargoPrefab(piece));
        ZNetView nv = piece.GetComponent<ZNetView>();
        bool valid = nv != null && nv.IsValid();
        if (!slotFree)
        {
            player.Message(MessageHud.MessageType.Center, Loc.T("cg_no_slot"));
            ModLog.Info("ALT-destroy of '" + Utils.GetPrefabName(piece.gameObject) + "' blocked for " +
                        Packer.PName(player) + ": no free inventory slot.");
        }
        else if (valid)
        {
            nv.ClaimOwnership(); // so the removal runs on this machine
            Pending = piece;
            PendingTime = Time.time;
        }
        else
        {
            // The piece has no valid network view: nothing to claim, the vanilla removal decides alone.
            Pending = null;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_RemovePiece.TryArm", RuleLog.StatusSeconds,
                $"Player_RemovePiece.TryArm: piece {piece.name}, slot free {slotFree}, network view valid {valid}, " +
                $"armed {Pending != null}");
        }

        return slotFree;
    }

    internal static void Postfix(bool __result)
    {
        if (!__result)
        {
            Pending = null;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RemovePiece.Postfix", RuleLog.StatusSeconds,
                $"RemovePiece postfix: removed {__result}, pending repack {(Pending != null ? Pending.name : "-")}");
        }
    }
}

[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
internal static class Piece_DropResources
{
    /// <summary>Seconds between ALT-destroy and the drop call after which the repack is given up.</summary>
    private const float RepackTimeoutSeconds = 1.5f;

    internal static bool Prefix(Piece __instance)
    {
        bool runVanilla = true;
        try
        {
            Piece pending = Player_RemovePiece.Pending;
            if (pending != null && ReferenceEquals(pending, __instance))
            {
                Player_RemovePiece.Pending = null;
                runVanilla = !Repack(__instance); // repacked = skip the normal material drops
            }
        }
        catch (Exception e)
        {
            ModLog.Error("Piece.DropResources hook failed" + " | " + e);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Piece_DropResources.Prefix", RuleLog.StatusSeconds,
                $"Piece_DropResources.Prefix: normal drops {runVanilla} - piece {__instance}");
        }

        return runVanilla;
    }

    /// <summary>
    ///     Puts the cargo of <paramref name="piece" /> into the local player's inventory instead of its materials.
    ///     Returns whether that happened (false = the normal material drops are used).
    /// </summary>
    private static bool Repack(Piece piece)
    {
        string pieceName = Utils.GetPrefabName(piece.gameObject);
        string skip = RepackBlocker(piece, pieceName);
        Player p = Player.m_localPlayer;
        GameObject prefab = skip == null ? CargoLookup.GetCargoPrefab(piece) : null;
        bool added = false;
        if (p != null && prefab != null)
        {
            ItemDrop.ItemData cargo = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            cargo.m_dropPrefab = prefab;
            cargo.m_stack = 1;
            cargo.m_quality = 1;
            added = p.GetInventory().AddItem(cargo);
            ReportRepack(piece, pieceName, p, added);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Piece_DropResources.Repack", RuleLog.StatusSeconds,
                $"Piece_DropResources.Repack: piece {pieceName}, blocker {skip ?? "<none>"}, player {p != null}, " +
                $"cargo prefab {prefab != null}, added {added}");
        }

        return added;
    }

    /// <summary>Why the repack of the piece cannot happen (free-build key, timeout), or null when it can.</summary>
    private static string RepackBlocker(Piece piece, string pieceName)
    {
        string blocker = null;
        if (Packer.FreeKeyActive(piece))
        {
            blocker = "free-build world key";
            ModLog.Verbose("Repack of '" + pieceName +
                           "' skipped: free-build world key is active, vanilla drops nothing.");
        }
        else if (Time.time - Player_RemovePiece.PendingTime > RepackTimeoutSeconds)
        {
            blocker = "timed out";
            ModLog.Warn("Repack of '" + pieceName + "' timed out (removal took >" + RepackTimeoutSeconds +
                        "s); normal drops used.");
        }
        else
        {
            // No free-build key and still within the timeout: the repack goes ahead.
            blocker = null;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("Piece_DropResources.RepackBlocker", RuleLog.StatusSeconds,
                $"Piece_DropResources.RepackBlocker: piece {pieceName} - {blocker ?? "<none>"}");
        }

        return blocker;
    }

    /// <summary>Tells the player and the log whether the cargo went into the inventory.</summary>
    private static void ReportRepack(Piece piece, string pieceName, Player p, bool added)
    {
        if (added)
        {
            p.Message(MessageHud.MessageType.Center,
                Loc.T("cg_repacked") + " " + Localization.instance.Localize(piece.m_name));
            ModLog.Info("Cargo repacked from piece '" + pieceName + "' by " + Packer.PName(p) +
                        " (normal drops skipped).");
        }
        else
        {
            ModLog.Warn("Repack of '" + pieceName + "' by " + Packer.PName(p) +
                        ": AddItem failed, normal material drops used.");
        }
    }
}
