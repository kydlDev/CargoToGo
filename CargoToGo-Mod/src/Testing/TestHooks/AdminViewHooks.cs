// AdminViewHooks.cs - the DrakesTestLab hooks of the admin-only "Player cargos" view.

using System.Collections.Generic;
using System.Text;
using CargoToGo.Features.AdminView.Domain;
using CargoToGo.Features.AdminView.Infrastructure;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace CargoToGo.Testing.TestHooks;

/// <summary>
///     Hooks for the admin view (user 2026-12-08). The lab player is the host, so the host is an admin: a request
///     reaches every client (the virtual player Bjornita records it), the own client answers itself, a request Bjornita
///     sends is refused (she is not on the admin list), a report she pushes without a request is ignored.
/// </summary>
internal static class AdminViewHooks
{
    private static int[] _mark = { 0, 0, 0, 0 };

    /// <summary>Is the "Player cargos" tab in the KY hub? Expected outcome: true for the host / admins.</summary>
    [TestHook("CargoToGo.adminTab")]
    private static bool AdminTab()
    {
        PlayerCargosPage.Tick();
        bool shown = PlayerCargosPage.Shown;
        ModLog.Verbose($"AdminViewHooks.AdminTab: returns {shown}");
        return shown;
    }

    /// <summary>Sends a cargo request now (throttle reset). Expected outcome: true on the host.</summary>
    [TestHook("CargoToGo.adminRequest")]
    private static bool AdminRequest()
    {
        CargoReportNet.ResetThrottle();
        bool sent = CargoReportNet.RequestIfDue();
        ModLog.Verbose($"AdminViewHooks.AdminRequest: returns {sent}");
        return sent;
    }

    /// <summary>
    ///     The admin's latest answers, one per player: "Name: piece xN (contents); ..." or "none". Use with
    ///     <c>contains</c>.
    /// </summary>
    [TestHook("CargoToGo.adminReports")]
    private static string AdminReports()
    {
        var sb = new StringBuilder();
        foreach (KeyValuePair<long, PlayerCargoReport> kv in CargoReportNet.Latest)
        {
            sb.Append(kv.Value.Name).Append(':');
            foreach (CargoLine line in kv.Value.Lines)
            {
                sb.Append(' ').Append(line.Piece).Append(" x").Append(line.Count).Append(" (")
                    .Append(AdminViewRules.ContentsText(line.Materials, line.Count, null)).Append(");");
            }

            sb.Append(' ');
        }

        string text = sb.Length > 0 ? sb.ToString().TrimEnd() : "none";
        ModLog.Verbose($"AdminViewHooks.AdminReports: returns {text}");
        return text;
    }

    /// <summary>
    ///     Remembers the counters now, so <c>CargoToGo.adminCounters</c> counts from here (a test or a repeat of it no
    ///     longer sees what earlier tests in the same game session did). Returns the counters it remembered.
    /// </summary>
    [TestHook("CargoToGo.adminCountersMark")]
    private static string AdminCountersMark()
    {
        _mark = new[]
            { CargoReportNet.Answered, CargoReportNet.Refused, CargoReportNet.Accepted, CargoReportNet.Ignored };
        string text = CountersText(_mark[0], _mark[1], _mark[2], _mark[3]);
        ModLog.Verbose($"AdminViewHooks.AdminCountersMark: remembered {text}");
        return text;
    }

    /// <summary>
    ///     "answered A refused R accepted C ignored I" since the last <c>CargoToGo.adminCountersMark</c> (since the
    ///     game started when no mark was taken).
    /// </summary>
    [TestHook("CargoToGo.adminCounters")]
    private static string AdminCounters()
    {
        string text = CountersText(CargoReportNet.Answered - _mark[0], CargoReportNet.Refused - _mark[1],
            CargoReportNet.Accepted - _mark[2], CargoReportNet.Ignored - _mark[3]);
        ModLog.Verbose($"AdminViewHooks.AdminCounters: returns {text} (mark {string.Join(",", _mark)})");
        return text;
    }

    private static string CountersText(int answered, int refused, int accepted, int ignored)
    {
        string text = $"answered {answered} refused {refused} accepted {accepted} ignored {ignored}";
        ModLog.Verbose($"AdminViewHooks.CountersText: returns {text}");
        return text;
    }

    /// <summary>
    ///     The page's section titles ("Player cargos" = still waiting, else one per player, then "About").
    /// </summary>
    [TestHook("CargoToGo.adminPage")]
    private static string AdminPage()
    {
        var sb = new StringBuilder();
        foreach (KySection s in PlayerCargosPage.Build().Sections)
        {
            sb.Append(s.Title).Append(" | ");
        }

        string text = sb.ToString();
        ModLog.Verbose($"AdminViewHooks.AdminPage: returns {text}");
        return text;
    }
}
