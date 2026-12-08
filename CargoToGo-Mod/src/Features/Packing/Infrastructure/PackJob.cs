// PackJob.cs - everything one pack of a piece's materials into a cargo works on.

using System.Collections.Generic;
using System.Text;
using CargoToGo.Core;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.Packing.Infrastructure;

/// <summary>
///     The state of one pack: who packs which piece, the cargo prefab and item, the sources, the cost rules that apply
///     and what has been taken so far (for the report and a rollback).
/// </summary>
internal sealed class PackJob
{
    internal PackJob(Player player, Piece piece)
    {
        Player = player;
        Piece = piece;
        PieceName = Utils.GetPrefabName(piece.gameObject);
        Prefab = CargoLookup.GetCargoPrefab(piece);
        Inventory = player.GetInventory();
        if (RuleLog.IsOn())
        {
            ModLog.Every("PackJob", RuleLog.StatusSeconds,
                $"PackJob: player={player}, piece={PieceName}, cargo prefab={Prefab}, inventory={Inventory != null}");
        }
    }

    internal Player Player { get; }

    internal Piece Piece { get; }

    internal string PieceName { get; }

    internal GameObject Prefab { get; }

    internal Inventory Inventory { get; }

    internal List<Source> Sources { get; set; }

    /// <summary>The free-build world key is set: nothing is needed and nothing is consumed.</summary>
    internal bool KeyFree { get; set; }

    /// <summary>
    ///     The world key or the nocost dev flag: no materials are needed (nocost still takes what is there).
    /// </summary>
    internal bool Free { get; set; }

    internal ItemDrop.ItemData Cargo { get; set; }

    internal List<TakenMaterial> Taken { get; } = new();

    internal StringBuilder Report { get; } = new();
}
