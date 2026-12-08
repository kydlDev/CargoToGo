using CargoToGo.Core;

namespace CargoToGo.Features.Packing.Infrastructure;

// ---------------------------------------------------------------- building with cargo
internal static class PlaceState
{
    public static Piece Piece;
    public static ItemDrop.ItemData Cargo;

    public static void Clear()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PlaceState.Clear", 2d,
                $"PlaceState.Clear: piece {Piece?.name ?? "-"}, cargo {Cargo?.m_shared?.m_name ?? "-"} forgotten");
        }

        Piece = null;
        Cargo = null;
    }
}
