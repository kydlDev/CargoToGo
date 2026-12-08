// CgText.cs - all player-facing texts of CargoToGo (English).

using System.Collections.Generic;

namespace CargoToGo.Shared;

/// <summary>
///     All player-facing texts of CargoToGo (English). Registered with the shared KydlCore.Common.Loc; keys start with
///     cg_.
/// </summary>
internal static class CgText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "cg_admin_title", "Player cargos" },
        { "cg_admin_only", "Only the host and server admins see this page." },
        { "cg_admin_waiting", "Waiting for answers... Players without CargoToGo never answer." },
        { "cg_admin_about", "About" },
        {
            "cg_admin_about_text",
            "Lists refresh every {0} s while this page is open. Each player's game answers with the cargos it " +
            "carries; a player without CargoToGo is not listed."
        },
        { "cg_admin_stale", "(no answer for {0} s)" },
        { "cg_admin_none", "No cargos." },
        { "cg_admin_piece", "Piece" },
        { "cg_admin_cargos", "Cargos" },
        { "cg_admin_contents", "Contents" }, { "cg_cant_pack", "This piece can't be packed into a cargo." },
        { "cg_no_slot", "No free inventory slot for a cargo." },
        { "cg_missing", "Missing materials:" },
        { "cg_packed", "Packed:" },
        { "cg_repacked", "Repacked:" },
        { "cg_unread", "Can't read this cargo's contents; not destroyed." },
        { "cg_unpacked", "Cargo unpacked: materials returned." },
        { "cg_unpacked_drop", "Cargo unpacked (some materials dropped: inventory full)." },
        { "cg_unpacked_free", "Cargo unpacked: no materials returned (free build)." },
        { "cg_cant_leave", "Cargo can't leave your inventory." },
        { "cg_cant_drop", "Cargo can't be dropped. Ctrl+Alt+Right-click unpacks it." },
        { "cg_cant_drop_foreign", "Cargo can't be dropped. Take it into your inventory first." },
        { "cg_use_only_build", "Cargo contents are only usable for building." },
        { "cg_unpack_own", "Cargo can only be unpacked from your own inventory." },
        { "cg_hint_pack", "Pack cargo" },
        { "cg_hint_repack", "Repack" },
        { "cg_tab_cargos", "Cargos" }
    };
}
