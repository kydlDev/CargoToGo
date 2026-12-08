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
        try
        {
            if (!ModSettings.On || !ModSettings.Repack.Value || __instance != Player.m_localPlayer || !Packer.Alt)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_RemovePiece.Prefix:24", RuleLog.StatusSeconds,
                        $"Player_RemovePiece.Prefix: returns true (line 24) - inputs (__instance={__instance})");
                }

                return true;
            }

            Piece piece = __instance.GetHoveringPiece();
            if (piece == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_RemovePiece.Prefix:26", RuleLog.StatusSeconds,
                        $"Player_RemovePiece.Prefix: returns true (line 26) - inputs (__instance={__instance})");
                }

                return true;
            }

            if (!Packer.IsBuiltFromCargo(piece) && !ModSettings.AltDestroyAnyPiece.Value)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_RemovePiece.Prefix:27", RuleLog.StatusSeconds,
                        $"Player_RemovePiece.Prefix: returns true (line 27) - inputs (__instance={__instance})");
                }

                return true;
            }

            if (CargoFactory.GetCargoPrefab(piece) == null)
            {
                ModLog.Warn("ALT-destroy of '" + Utils.GetPrefabName(piece.gameObject) +
                            "': no cargo prefab exists, using normal destroy.");
                return true;
            }

            if (!__instance.GetInventory().HaveEmptySlot())
            {
                __instance.Message(MessageHud.MessageType.Center, Loc.T("cg_no_slot"));
                ModLog.Info("ALT-destroy of '" + Utils.GetPrefabName(piece.gameObject) + "' blocked for " +
                            Packer.PName(__instance) + ": no free inventory slot.");
                return false;
            }

            ZNetView nv = piece.GetComponent<ZNetView>();
            if (nv == null || !nv.IsValid())
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_RemovePiece.Prefix:36", RuleLog.StatusSeconds,
                        $"Player_RemovePiece.Prefix: returns true (line 36) - inputs (__instance={__instance})");
                }

                return true;
            }

            nv.ClaimOwnership(); // so the removal runs on this machine
            Pending = piece;
            PendingTime = Time.time;
        }
        catch (Exception e)
        {
            ModLog.Error("RemovePiece hook failed" + " | " + e);
            Pending = null;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RemovePiece.Prefix:end", RuleLog.StatusSeconds,
                $"RemovePiece prefix: removal goes on, pending repack {(Pending != null ? Pending.name : "-")}");
        }

        return true;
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
    internal static bool Prefix(Piece __instance)
    {
        try
        {
            Piece pending = Player_RemovePiece.Pending;
            if (pending == null || !ReferenceEquals(pending, __instance))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Piece_DropResources.Prefix:56", RuleLog.StatusSeconds,
                        $"Piece_DropResources.Prefix: returns true (line 56) - inputs (__instance={__instance})");
                }

                return true;
            }

            Player_RemovePiece.Pending = null;
            string pieceName = Utils.GetPrefabName(__instance.gameObject);
            if (Packer.FreeKeyActive(__instance))
            {
                ModLog.Verbose("Repack of '" + pieceName +
                               "' skipped: free-build world key is active, vanilla drops nothing.");
                return true;
            }

            if (Time.time - Player_RemovePiece.PendingTime > 1.5f)
            {
                ModLog.Warn("Repack of '" + pieceName + "' timed out (removal took >1.5s); normal drops used.");
                return true;
            }

            Player p = Player.m_localPlayer;
            GameObject prefab = CargoFactory.GetCargoPrefab(__instance);
            if (p == null || prefab == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Piece_DropResources.Prefix:68", RuleLog.StatusSeconds,
                        $"Piece_DropResources.Prefix: returns true (line 68) - inputs (__instance={__instance})");
                }

                return true;
            }

            ItemDrop.ItemData cargo = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            cargo.m_dropPrefab = prefab;
            cargo.m_stack = 1;
            cargo.m_quality = 1;
            if (!p.GetInventory().AddItem(cargo))
            {
                ModLog.Warn("Repack of '" + pieceName + "' by " + Packer.PName(p) +
                            ": AddItem failed, normal material drops used.");
                return true; // no room: fall back to normal drops
            }

            p.Message(MessageHud.MessageType.Center,
                Loc.T("cg_repacked") + " " + Localization.instance.Localize(__instance.m_name));
            ModLog.Info("Cargo repacked from piece '" + pieceName + "' by " + Packer.PName(p) +
                        " (normal drops skipped).");
            return false; // skip the normal material drops
        }
        catch (Exception e)
        {
            ModLog.Error("Piece.DropResources hook failed" + " | " + e);
            return true;
        }
    }
}
