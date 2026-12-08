// AdminViewRules.cs - the game-free decisions of the admin view: who may ask, when to ask, which answers count.

using System;
using System.Collections.Generic;
using System.Text;
using CargoToGo.Core;

namespace CargoToGo.Features.AdminView.Domain;

/// <summary>
///     What the admin-only "Player cargos" page decides (user 2026-12-08). No Unity / Valheim types: the game code
///     reads the network facts and asks here.
/// </summary>
internal static class AdminViewRules
{
    /// <summary>Seconds between two cargo requests while the page is shown.</summary>
    internal const double RequestInterval = 5d;

    /// <summary>Seconds after a request in which answers are taken.</summary>
    internal const double AnswerWindow = 15d;

    /// <summary>Seconds after which a player's answer is shown as old.</summary>
    internal const double StaleAfter = 20d;

    /// <summary>
    ///     A client answers a cargo request only with the mod on and when the request comes from the server (host) or a
    ///     player on the server's admin list - or from itself when it is an admin. Everyone else gets nothing.
    /// </summary>
    internal static bool MayAnswer(bool modOn, bool senderIsServer, bool senderIsAdmin)
    {
        bool answer = modOn && (senderIsServer || senderIsAdmin);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewRules.MayAnswer", RuleLog.StatusSeconds,
                $"AdminViewRules.MayAnswer: returns {answer} - modOn={modOn}, senderIsServer={senderIsServer}, " +
                $"senderIsAdmin={senderIsAdmin}");
        }

        return answer;
    }

    /// <summary>A new request is due when none was sent yet or the last one is older than the interval.</summary>
    internal static bool ShouldRequest(double now, double lastRequest, double interval)
    {
        bool due = lastRequest < 0d || now - lastRequest >= interval;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewRules.ShouldRequest", RuleLog.StatusSeconds,
                $"AdminViewRules.ShouldRequest: returns {due} - now={now}, lastRequest={lastRequest}, " +
                $"interval={interval}");
        }

        return due;
    }

    /// <summary>
    ///     An answer counts only on an admin's client that asked within the answer window (nobody can push cargo lists
    ///     onto a client that did not ask).
    /// </summary>
    internal static bool AcceptReport(bool selfIsAdmin, double now, double lastRequest, double window)
    {
        bool accept = selfIsAdmin && lastRequest >= 0d && now >= lastRequest && now - lastRequest <= window;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewRules.AcceptReport", RuleLog.StatusSeconds,
                $"AdminViewRules.AcceptReport: returns {accept} - selfIsAdmin={selfIsAdmin}, now={now}, " +
                $"lastRequest={lastRequest}, window={window}");
        }

        return accept;
    }

    /// <summary>True when an answer received at <paramref name="received" /> is older than the limit.</summary>
    internal static bool IsStale(double now, double received, double maxAge)
    {
        bool stale = now - received > maxAge;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewRules.IsStale", RuleLog.StatusSeconds,
                $"AdminViewRules.IsStale: returns {stale} - now={now}, received={received}, maxAge={maxAge}");
        }

        return stale;
    }

    /// <summary>
    ///     What a stack of <paramref name="count" /> cargos holds in total, e.g. "Wood x4, Stone x2" (names through
    ///     <paramref name="name" />, the game's localisation in game, the token itself in tests).
    /// </summary>
    internal static string ContentsText(IList<MaterialAmount> perCargo, int count, Func<string, string> name)
    {
        var sb = new StringBuilder();
        foreach (MaterialAmount m in perCargo ?? new List<MaterialAmount>())
        {
            if (sb.Length > 0)
            {
                sb.Append(", ");
            }

            sb.Append(name != null ? name(m.Token) : m.Token).Append(" x").Append(m.Amount * count);
        }

        string text = sb.Length > 0 ? sb.ToString() : "-";
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AdminViewRules.ContentsText", RuleLog.StatusSeconds,
                $"AdminViewRules.ContentsText: returns {text} - count={count}");
        }

        return text;
    }
}
