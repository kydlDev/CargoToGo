// CargoReportNet.cs - the two routed RPCs of the admin view: "send me your cargos" and the answer.

using System;
using System.Collections.Generic;
using CargoToGo.Configuration;
using CargoToGo.Features.AdminView.Domain;
using CargoToGo.Features.Packing.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace CargoToGo.Features.AdminView.Infrastructure;

/// <summary>One player's latest answer: name, when it came (Time.time) and the cargo stacks.</summary>
internal sealed class PlayerCargoReport
{
    internal PlayerCargoReport(string name, double received, List<CargoLine> lines)
    {
        Name = name;
        Received = received;
        Lines = lines;
        ModLog.Verbose($"PlayerCargoReport(name={name}, received={received}, lines={lines?.Count ?? 0})");
    }

    internal string Name { get; }
    internal double Received { get; }
    internal List<CargoLine> Lines { get; }
}

/// <summary>
///     The admin view's network part. An admin's client sends <see cref="RequestRpc" /> to everybody (the server routes
///     it; the server itself does not need the mod). Each client with CargoToGo checks the sender against the server's
///     admin list it already has (AdminViewRules.MayAnswer) and answers the sender alone with its cargo list
///     (<see cref="ReportRpc" />, CargoReportCodec text). The asking client keeps the latest answer per player. Limit:
///     routed RPC sender ids are not checked by the game, so a modified client could pose as an admin; the data is
///     low-sensitivity (what cargos a player carries), so this is accepted (D-032).
/// </summary>
internal static class CargoReportNet
{
    internal const string RequestRpc = "CargoToGo_CargoReportRequest";
    internal const string ReportRpc = "CargoToGo_CargoReport";

    private const double LogEvery = 5d;
    private const double RefusedLogEvery = 10d;

    private static readonly Dictionary<long, PlayerCargoReport> Reports = new();
    private static ZRoutedRpc _registeredOn;
    private static double _lastRequest = -1d;

    internal static int Answered { get; private set; }
    internal static int Refused { get; private set; }
    internal static int Accepted { get; private set; }
    internal static int Ignored { get; private set; }

    internal static IEnumerable<KeyValuePair<long, PlayerCargoReport>> Latest => Reports;

    /// <summary>Registers both RPCs once per ZRoutedRpc instance (a new one comes with every world join).</summary>
    internal static bool EnsureRegistered()
    {
        ZRoutedRpc rpc = ZRoutedRpc.instance;
        bool fresh = rpc != null && !ReferenceEquals(rpc, _registeredOn);
        if (fresh)
        {
            rpc.Register(RequestRpc, OnRequest);
            rpc.Register<string>(ReportRpc, OnReport);
            _registeredOn = rpc;
            Reports.Clear();
            _lastRequest = -1d;
            ModLog.Info("Admin view: cargo report RPCs " + RequestRpc + " / " + ReportRpc + " registered (self " +
                        ZNet.GetUID() + ").");
        }

        bool ready = rpc != null && ReferenceEquals(rpc, _registeredOn);
        ModLog.Every("CargoReportNet.EnsureRegistered", LogEvery,
            $"CargoReportNet.EnsureRegistered: returns {ready} - fresh={fresh}");
        return ready;
    }

    /// <summary>Asks every client for its cargos when the throttle allows it; true when a request went out.</summary>
    internal static bool RequestIfDue()
    {
        double now = Time.time;
        bool sent = EnsureRegistered() && AdminSelf() &&
                    AdminViewRules.ShouldRequest(now, _lastRequest, AdminViewRules.RequestInterval);
        if (sent)
        {
            _lastRequest = now;
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RequestRpc);
        }

        ModLog.Every("CargoReportNet.RequestIfDue", LogEvery,
            $"CargoReportNet.RequestIfDue: returns {sent} - now={now}");
        return sent;
    }

    /// <summary>Forget the throttle (tests: the next RequestIfDue sends at once).</summary>
    internal static void ResetThrottle()
    {
        _lastRequest = -1d;
        ModLog.Verbose($"CargoReportNet.ResetThrottle: lastRequest -1 (was reset), {Reports.Count} report(s) kept");
    }

    /// <summary>True on the host and on a client whose player is on the server's admin list.</summary>
    internal static bool AdminSelf()
    {
        bool admin = ZNet.instance != null && ZNet.instance.LocalPlayerIsAdminOrHost();
        ModLog.Every("CargoReportNet.AdminSelf", LogEvery, $"CargoReportNet.AdminSelf: returns {admin}");
        return admin;
    }

    /// <summary>The name of the player behind a peer id, from the server's player list.</summary>
    internal static string NameOf(long peer)
    {
        string name = peer == ZNet.GetUID() && Player.m_localPlayer != null
            ? Player.m_localPlayer.GetPlayerName()
            : null;
        if (name == null && ZNet.instance != null)
        {
            foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
            {
                if (info.m_characterID.UserID == peer)
                {
                    name = info.m_name;
                    break;
                }
            }
        }

        string shown = name ?? "peer " + peer;
        ModLog.Every("CargoReportNet.NameOf", LogEvery, $"CargoReportNet.NameOf: returns {shown} - peer={peer}");
        return shown;
    }

    private static void OnRequest(long sender)
    {
        try
        {
            bool answer = AdminViewRules.MayAnswer(ModSettings.On, SenderIsServer(sender), SenderIsAdmin(sender));
            if (answer)
            {
                string text = CargoReportCodec.Encode(OwnCargos());
                ZRoutedRpc.instance.InvokeRoutedRPC(sender, ReportRpc, text);
                Answered++;
            }
            else
            {
                Refused++;
                ModLog.Every("CargoReportNet.Refused", RefusedLogEvery,
                    "Admin view: cargo request from " + NameOf(sender) + " refused (not the server, not an admin).");
            }

            ModLog.Verbose($"CargoReportNet.OnRequest: answered={answer} - sender={sender}");
        }
        catch (Exception e)
        {
            ModLog.Error($"Admin view: answering a cargo request threw - type={e.GetType().FullName}, " +
                         $"message={e.Message}, sender={sender} | {e}");
        }
    }

    private static void OnReport(long sender, string text)
    {
        try
        {
            double now = Time.time;
            bool accept = AdminViewRules.AcceptReport(AdminSelf(), now, _lastRequest, AdminViewRules.AnswerWindow);
            if (accept)
            {
                List<CargoLine> lines = CargoReportCodec.Decode(text, out int skipped);
                Reports[sender] = new PlayerCargoReport(NameOf(sender), now, lines);
                Accepted++;
                if (skipped > 0)
                {
                    ModLog.Warn("Admin view: " + skipped + " broken cargo line(s) from " + NameOf(sender) +
                                " skipped.");
                }
            }
            else
            {
                Ignored++;
            }

            ModLog.Verbose($"CargoReportNet.OnReport: accepted={accept} - sender={sender}, chars={text?.Length ?? 0}");
        }
        catch (Exception e)
        {
            ModLog.Error($"Admin view: reading a cargo report threw - type={e.GetType().FullName}, " +
                         $"message={e.Message}, sender={sender} | {e}");
        }
    }

    /// <summary>The server's own peer id: this client's when it hosts, else the server peer's.</summary>
    private static bool SenderIsServer(long sender)
    {
        ZNet net = ZNet.instance;
        long server;
        if (net != null && net.IsServer())
        {
            server = ZNet.GetUID();
        }
        else if (net != null)
        {
            server = net.GetServerPeer()?.m_uid ?? 0L;
        }
        else
        {
            server = 0L; // no network yet: nobody is the server
        }

        bool isServer = server != 0L && sender == server;
        ModLog.Every("CargoReportNet.SenderIsServer", LogEvery,
            $"CargoReportNet.SenderIsServer: returns {isServer} - sender={sender}, server={server}");
        return isServer;
    }

    private static bool SenderIsAdmin(long sender)
    {
        bool admin = sender == ZNet.GetUID() ? AdminSelf() : ListedAdmin(sender);
        ModLog.Every("CargoReportNet.SenderIsAdmin", LogEvery,
            $"CargoReportNet.SenderIsAdmin: returns {admin} - sender={sender}");
        return admin;
    }

    private static bool ListedAdmin(long sender)
    {
        bool admin = false;
        if (ZNet.instance != null)
        {
            foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
            {
                if (info.m_characterID.UserID == sender)
                {
                    admin = ZNet.instance.PlayerIsAdmin(info.m_userInfo.m_id);
                    break;
                }
            }
        }

        ModLog.Every("CargoReportNet.ListedAdmin", LogEvery,
            $"CargoReportNet.ListedAdmin: returns {admin} - sender={sender}");
        return admin;
    }

    /// <summary>The local player's cargo stacks with what one cargo of each holds.</summary>
    internal static List<CargoLine> OwnCargos()
    {
        var lines = new List<CargoLine>();
        Player p = Player.m_localPlayer;
        if (p != null)
        {
            foreach (ItemDrop.ItemData it in p.GetInventory().GetAllItems())
            {
                if (CargoLookup.IsCargo(it))
                {
                    lines.Add(LineOf(it));
                }
            }
        }

        ModLog.Verbose($"CargoReportNet.OwnCargos: returns {lines.Count} stack(s) - player={p != null}");
        return lines;
    }

    private static CargoLine LineOf(ItemDrop.ItemData cargo)
    {
        Piece piece = CargoLookup.PrefabPieceOf(cargo);
        var materials = new List<MaterialAmount>();
        if (piece != null && piece.m_resources != null)
        {
            foreach (Piece.Requirement r in piece.m_resources)
            {
                if (r.m_resItem != null && r.m_amount > 0)
                {
                    materials.Add(new MaterialAmount(r.m_resItem.m_itemData.m_shared.m_name, r.m_amount));
                }
            }
        }

        var line = new CargoLine(CargoLookup.PieceNameOf(cargo), piece != null ? piece.m_name : "", cargo.m_stack,
            materials);
        ModLog.Verbose($"CargoReportNet.LineOf: returns {line.Piece} x{line.Count} - materials={materials.Count}");
        return line;
    }
}
