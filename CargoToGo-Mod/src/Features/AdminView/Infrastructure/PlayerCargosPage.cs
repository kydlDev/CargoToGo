// PlayerCargosPage.cs - the admin-only "Player cargos" tab of the KY hub (F6): every online player's cargos.

using System.Collections.Generic;
using System.Globalization;
using CargoToGo.Bootstrap;
using CargoToGo.Core;
using CargoToGo.Features.AdminView.Domain;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;

namespace CargoToGo.Features.AdminView.Infrastructure;

/// <summary>
///     The admin-only F6 tab (user 2026-12-08): one section per player who answered, a row per cargo stack with what it
///     holds. KyPage has no hover tooltips, so the contents are shown in the row. The tab exists only while this client
///     is the host or on the server's admin list (<see cref="Tick" />, every 2 s from the plugin).
/// </summary>
internal static class PlayerCargosPage
{
    internal const string TabId = "player-cargos";
    private const int TabOrder = 20;
    private const float TickSeconds = 2f;
    private const double LogEvery = 5d;

    private static float _nextTick;

    internal static bool Shown => KyHub.HasTab(CargoToGoPlugin.ModGuid, TabId);

    /// <summary>Adds the tab for admins and removes it for everyone else; cheap, runs every 2 s.</summary>
    internal static bool Tick()
    {
        bool ran = Time.time >= _nextTick;
        if (ran)
        {
            _nextTick = Time.time + TickSeconds;
            Apply(AdminViewFeature.Running && Player.m_localPlayer != null && CargoReportNet.AdminSelf(), Shown);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerCargosPage.Tick", RuleLog.StatusSeconds, $"PlayerCargosPage.Tick: returns {ran}");
        }

        return ran;
    }

    /// <summary>Removes the tab (mod unload).</summary>
    internal static bool Remove()
    {
        KyHub.RemoveTab(CargoToGoPlugin.ModGuid, TabId);
        bool gone = !Shown;
        ModLog.Verbose($"PlayerCargosPage.Remove: returns {gone}");
        return gone;
    }

    /// <summary>The page; KydlCore rebuilds it every 2 s while it is shown, which also asks for fresh lists.</summary>
    internal static KyPage Build()
    {
        var page = new KyPage();
        if (!CargoReportNet.AdminSelf())
        {
            page.Section(Loc.T("cg_admin_title")).Note(Loc.T("cg_admin_only"));
            ModLog.Verbose(
                $"PlayerCargosPage.Build: returns the admins-only note - sections={page.Sections.Count}, admin=false");
            return page;
        }

        CargoReportNet.RequestIfDue();
        double now = Time.time;
        int players = 0;
        foreach (KeyValuePair<long, PlayerCargoReport> kv in CargoReportNet.Latest)
        {
            AddPlayer(page, kv.Value, now);
            players++;
        }

        if (players == 0)
        {
            page.Section(Loc.T("cg_admin_title")).Note(Loc.T("cg_admin_waiting"));
        }

        page.Section(Loc.T("cg_admin_about")).Note(Loc.T("cg_admin_about_text")
            .Replace("{0}", ((int)AdminViewRules.RequestInterval).ToString(CultureInfo.InvariantCulture)));
        ModLog.Verbose($"PlayerCargosPage.Build: returns {players} player section(s)");
        return page;
    }

    /// <summary>Adds or removes the tab when wanted and shown disagree; else keeps the RPCs registered.</summary>
    private static void Apply(bool wanted, bool shown)
    {
        if (wanted && !shown)
        {
            CargoReportNet.EnsureRegistered();
            KyTab tab = KyHub.AddPage(CargoToGoPlugin.ModGuid, TabId, Loc.T("cg_admin_title"), Build, TabOrder);
            ModLog.Info("Admin view: 'Player cargos' tab " + (tab != null ? "added" : "FAILED") + ".");
        }
        else if (!wanted && shown)
        {
            KyHub.RemoveTab(CargoToGoPlugin.ModGuid, TabId);
            ModLog.Info("Admin view: 'Player cargos' tab removed (feature running " + AdminViewFeature.Running +
                        ", admin / host " + CargoReportNet.AdminSelf() + ").");
        }
        else
        {
            bool registered = !wanted || CargoReportNet.EnsureRegistered(); // a new world brings a new ZRoutedRpc

            if (RuleLog.IsOn())
            {
                ModLog.Every("PlayerCargosPage.Apply", LogEvery,
                    $"PlayerCargosPage.Apply: no change - wanted={wanted}, shown={shown}, registered={registered}");
            }
        }
    }

    private static void AddPlayer(KyPage page, PlayerCargoReport report, double now)
    {
        bool stale = AdminViewRules.IsStale(now, report.Received, AdminViewRules.StaleAfter);
        int age = Mathf.Max(0, (int)(now - report.Received));
        KySection s = page.Section(stale
            ? report.Name + " " + Loc.T("cg_admin_stale").Replace("{0}", age.ToString(CultureInfo.InvariantCulture))
            : report.Name);
        if (report.Lines.Count == 0)
        {
            s.Note(Loc.T("cg_admin_none"));
        }
        else
        {
            var rows = new List<IList<KyCell>>();
            foreach (CargoLine line in report.Lines)
            {
                rows.Add(new List<KyCell>
                {
                    KyCell.Label(PieceText(line.PieceToken, line.Piece)),
                    KyCell.Label(line.Count.ToString(CultureInfo.InvariantCulture)),
                    KyCell.Label(AdminViewRules.ContentsText(line.Materials, line.Count, Localized))
                });
            }

            s.Table(new List<string> { Loc.T("cg_admin_piece"), Loc.T("cg_admin_cargos"), Loc.T("cg_admin_contents") },
                rows.ConvertAll(r => new List<KyCell>(r).ToArray()));
        }

        ModLog.Verbose($"PlayerCargosPage.AddPlayer: {report.Name} - lines={report.Lines.Count}, stale={stale}");
    }

    private static string PieceText(string token, string fallback)
    {
        string text = string.IsNullOrEmpty(token) ? fallback : Localized(token);

        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerCargosPage.PieceText", LogEvery,
                $"PlayerCargosPage.PieceText: returns {text} - token={token}");
        }

        return text;
    }

    private static string Localized(string token)
    {
        string text = Localization.instance != null ? Localization.instance.Localize(token) : token;

        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerCargosPage.Localized", LogEvery,
                $"PlayerCargosPage.Localized: returns {text} - token={token}");
        }

        return text;
    }
}
