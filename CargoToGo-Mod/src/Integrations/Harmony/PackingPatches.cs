// PackingPatches.cs - Harmony patches for packing a cargo and building with one.

using System;
using CargoToGo.Configuration;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace CargoToGo.Integrations.Harmony;

// MIGRATION_PLAN A5: every Harmony patch lives in src/Integrations/Harmony. Packing and building with a cargo (feature
// Packing: [PackInWorld] Enable). Decisions live in Packer / CargoFactory / PlaceState.
[HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
internal static class Player_TryPlacePiece
{
    internal static bool Prefix(Player __instance, Piece piece, ref bool __result)
    {
        bool runVanilla = true;
        try
        {
            PlaceState.Clear();
            bool local = __instance == Player.m_localPlayer && piece != null;
            bool packing = local && ModSettings.On && ModSettings.PackInWorld.Value && Packer.PackChord;
            if (packing)
            {
                Packer.TryPack(__instance, piece);
                __result = false; // never place while Ctrl+Alt is held
                runVanilla = false;
            }
            else if (local)
            {
                RememberCargo(__instance, piece);
            }
            else
            {
                // Another player's placement, or no piece: CargoToGo leaves it to vanilla.
                runVanilla = true;
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("Player_TryPlacePiece.Prefix:result", RuleLog.StatusSeconds,
                    $"Player_TryPlacePiece.Prefix: local {local}, packing {packing}, placing goes on {runVanilla} - " +
                    $"piece {piece}");
            }
        }
        catch (Exception e)
        {
            ModLog.Error("TryPlacePiece hook failed" + " | " + e);
        }

        return runVanilla;
    }

    /// <summary>
    ///     Remembers the cargo the placement will use instead of the materials (ConsumeResources reads it), when the
    ///     mod is on, placing costs materials and the inventory holds a cargo of the piece.
    /// </summary>
    private static void RememberCargo(Player player, Piece piece)
    {
        bool costs = ModSettings.On && !player.NoCostCheat();
        ItemDrop.ItemData cargo = costs ? CargoLookup.FindCargoFor(player.GetInventory(), piece) : null;
        if (cargo != null)
        {
            PlaceState.Piece = piece;
            PlaceState.Cargo = cargo;
        }

        ModLog.Verbose("Player_TryPlacePiece.RememberCargo: '" + Utils.GetPrefabName(piece.gameObject) +
                       "' - placing costs materials " + costs + ", placed with a cargo " + (cargo != null));
    }
}

[HarmonyPatch(typeof(Player), "UpdatePlacement")]
internal static class Player_UpdatePlacement
{
    internal static void Postfix()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PlaceState.ClearPostfix", RuleLog.StatusSeconds,
                $"placement postfix: placement state cleared (piece {PlaceState.Piece?.name ?? "-"})");
        }

        PlaceState.Clear();
    }
}

[HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
internal static class Player_ConsumeResources
{
    internal static bool Prefix(Player __instance, Piece.Requirement[] requirements)
    {
        try
        {
            if (PlaceState.Cargo == null || PlaceState.Piece == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_ConsumeResources.Prefix:50", RuleLog.StatusSeconds,
                        $"Player_ConsumeResources.Prefix: returns true (line 50) - inputs (__instance={__instance}, " +
                        $"requirements={requirements})");
                }

                return true;
            }

            if (!ReferenceEquals(requirements, PlaceState.Piece.m_resources))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_ConsumeResources.Prefix:51", RuleLog.StatusSeconds,
                        $"Player_ConsumeResources.Prefix: returns true (line 51) - inputs (__instance={__instance}, " +
                        $"requirements={requirements})");
                }

                return true;
            }

            ItemDrop.ItemData cargo = PlaceState.Cargo;
            PlaceState.Cargo = null;
            bool removed = __instance.GetInventory().RemoveOneItem(cargo); // one cargo of its stack
            if (removed)
            {
                ModLog.Info("Cargo used: '" + Utils.GetPrefabName(PlaceState.Piece.gameObject) +
                            "' built from a cargo by " + Packer.PName(__instance) + ".");
            }
            else
            {
                ModLog.Warn("Cargo for '" + Utils.GetPrefabName(PlaceState.Piece.gameObject) +
                            "' could not be removed from the inventory; falling back to normal material use.");
            }

            return !removed; // consumed the cargo -> skip normal material use
        }
        catch (Exception e)
        {
            ModLog.Error("ConsumeResources hook failed" + " | " + e);
            return true;
        }
    }
}

// Mark the freshly placed piece as "built from cargo".
[HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
internal static class Piece_SetCreator
{
    internal static void Postfix(Piece __instance)
    {
        try
        {
            if (PlaceState.Cargo == null || PlaceState.Piece == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Piece_SetCreator.Postfix:71", RuleLog.StatusSeconds,
                        $"Piece_SetCreator.Postfix: returns (line 71) - inputs (__instance={__instance})");
                }

                return;
            }

            if (Utils.GetPrefabName(__instance.gameObject) != Utils.GetPrefabName(PlaceState.Piece.gameObject))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Piece_SetCreator.Postfix:72", RuleLog.StatusSeconds,
                        $"Piece_SetCreator.Postfix: returns (line 72) - inputs (__instance={__instance})");
                }

                return;
            }

            ZNetView nv = __instance.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid())
            {
                nv.GetZDO().Set(Packer.BuiltFromCargoKey, true);
                ModLog.Verbose("Tagged placed '" + __instance.name + "' as built from cargo.");
            }
        }
        catch (Exception e)
        {
            ModLog.Error("SetCreator hook failed" + " | " + e);
        }
    }
}

// Having a cargo (or ALT-packing from chests) counts as "can build" for the ghost / placement check.
[HarmonyPatch(typeof(Player), nameof(Player.HaveRequirements), typeof(Piece), typeof(Player.RequirementMode))]
internal static class Player_HaveRequirements
{
    internal static void Postfix(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
    {
        try
        {
            if (!NotOurs(__instance, piece, mode, __result))
            {
                bool covered = CargoOrPackCovers(__instance, piece);
                bool usable = covered && StationAndDlcAllow(__instance, piece);
                __result = usable;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Player_HaveRequirements.Postfix:result", RuleLog.StatusSeconds,
                        $"Player_HaveRequirements.Postfix: piece {piece.name}, mode {mode} - cargo or pack covers " +
                        $"{covered}, can build {usable}");
                }
            }
        }
        catch (Exception e)
        {
            ModLog.Error("HaveRequirements hook failed" + " | " + e);
        }
    }

    /// <summary>
    ///     True when the vanilla answer stands: it already says yes, the mod is off, only "is known" is asked, or it is
    ///     not the local player's piece. Cheap checks only (this runs for every piece of the build menu).
    /// </summary>
    private static bool NotOurs(Player player, Piece piece, Player.RequirementMode mode, bool vanilla)
    {
        bool vanillaStands = vanilla || !ModSettings.On || mode == Player.RequirementMode.IsKnown;
        bool notOurs = vanillaStands || piece == null || player != Player.m_localPlayer;
        if (notOurs && RuleLog.IsOn())
        {
            ModLog.Every("Player_HaveRequirements.NotOurs", RuleLog.StatusSeconds,
                $"Player_HaveRequirements.NotOurs: vanilla answer stands - vanilla {vanilla}, EnableMod " +
                $"{ModSettings.On}, mode {mode}, piece {piece}, local {player == Player.m_localPlayer}");
        }

        return notOurs;
    }

    /// <summary>
    ///     A cargo of the piece is in the inventory, or Ctrl+Alt packing of the selected piece could take its
    ///     materials.
    /// </summary>
    private static bool CargoOrPackCovers(Player player, Piece piece)
    {
        bool hasCargo = CargoLookup.FindCargoFor(player.GetInventory(), piece) != null;
        bool packing = ModSettings.PackInWorld.Value && Packer.PackChord && piece == player.GetSelectedPiece();
        bool covers = hasCargo || (packing && Packer.CanPack(player, piece));
        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_HaveRequirements.CargoOrPackCovers", RuleLog.StatusSeconds,
                $"Player_HaveRequirements.CargoOrPackCovers: piece {piece.name} - cargo {hasCargo}, packing " +
                $"{packing}, covers {covers}");
        }

        return covers;
    }

    /// <summary>The piece's crafting station is in range (when it needs one) and its DLC is installed.</summary>
    private static bool StationAndDlcAllow(Player player, Piece piece)
    {
        bool station = piece.m_craftingStation == null ||
                       CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name,
                           player.transform.position);
        bool dlc = string.IsNullOrEmpty(piece.m_dlc) || DLCMan.instance.IsDLCInstalled(piece.m_dlc);
        bool allow = station && dlc;
        if (RuleLog.IsOn())
        {
            ModLog.Every("Player_HaveRequirements.StationAndDlcAllow", RuleLog.StatusSeconds,
                $"Player_HaveRequirements.StationAndDlcAllow: piece {piece.name} - station {station}, dlc {dlc}");
        }

        return allow;
    }
}

// ---------------------------------------------------------------- Ctrl+Alt + left click in the hammer menu
[HarmonyPatch(typeof(Hud), "OnLeftClickPiece")]
internal static class Hud_OnLeftClickPiece
{
    internal static void Postfix()
    {
        try
        {
            Player p = Player.m_localPlayer;
            if (p == null || !ModSettings.On || !ModSettings.PackInWorld.Value || !Packer.PackChord)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("Hud_OnLeftClickPiece.Postfix:113", RuleLog.StatusSeconds,
                        "Hud_OnLeftClickPiece.Postfix: no pack (player " + (p != null) + ", EnableMod " +
                        ModSettings.On + ", PackInWorld " + ModSettings.PackInWorld.Value + ", chord " +
                        Packer.PackChord + ")");
                }

                return;
            }

            Piece piece = p.GetSelectedPiece();
            if (piece != null)
            {
                Packer.TryPack(p, piece);
            }
        }
        catch (Exception e)
        {
            ModLog.Error("Hud.OnLeftClickPiece hook failed" + " | " + e);
        }
    }
}
