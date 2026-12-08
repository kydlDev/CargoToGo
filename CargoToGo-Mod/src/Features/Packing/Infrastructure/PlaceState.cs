// PlaceState.cs - the piece and cargo of the build in progress with a cargo.

using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Infrastructure;

// ---------------------------------------------------------------- building with cargo
internal static class PlaceState
{
    internal static Piece Piece { get; set; }
    internal static ItemDrop.ItemData Cargo { get; set; }

    internal static void Clear()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PlaceState.Clear", RuleLog.StatusSeconds,
                $"PlaceState.Clear: piece {Piece?.name ?? "-"}, cargo {Cargo?.m_shared?.m_name ?? "-"} forgotten");
        }

        Piece = null;
        Cargo = null;
    }
}
