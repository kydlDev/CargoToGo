// CargoReport.cs - one player's cargo list for the admin view, and its text form on the network.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CargoToGo.Core;

namespace CargoToGo.Features.AdminView.Domain;

/// <summary>One material of a cargo: the item's shared name (e.g. "$item_wood") and how many one cargo holds.</summary>
internal sealed class MaterialAmount
{
    internal MaterialAmount(string token, int amount)
    {
        Token = token ?? "";
        Amount = amount;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MaterialAmount.MaterialAmount", RuleLog.StatusSeconds,
                $"MaterialAmount(token={Token}, amount={amount})");
        }
    }

    internal string Token { get; }
    internal int Amount { get; }
}

/// <summary>
///     One stack of cargos a player holds: the piece's prefab name, its display token (e.g. "$piece_woodfloor"), how
///     many cargos and what ONE cargo holds.
/// </summary>
internal sealed class CargoLine
{
    internal CargoLine(string piece, string pieceToken, int count, IList<MaterialAmount> materials)
    {
        Piece = piece ?? "";
        PieceToken = pieceToken ?? "";
        Count = count;
        Materials = materials ?? new List<MaterialAmount>();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoLine.CargoLine", RuleLog.StatusSeconds,
                $"CargoLine(piece={Piece}, pieceToken={PieceToken}, count={count}, materials={Materials.Count})");
        }
    }

    internal string Piece { get; }
    internal string PieceToken { get; }
    internal int Count { get; }
    internal IList<MaterialAmount> Materials { get; }
}

/// <summary>
///     The text form of a cargo list sent from a player's client to the admin who asked (one routed RPC string, no game
///     types, so the unit tests cover it). One line per cargo stack: <c>piece|token|count|mat:amount;mat:amount</c>.
///     Separators inside names are replaced; a broken line is skipped, never thrown on (the text comes from another
///     client).
/// </summary>
internal static class CargoReportCodec
{
    /// <summary>At most this many cargo lines are sent or read (bounds the package a client may send).</summary>
    internal const int MaxLines = 200;

    private const char LineSep = '\n';
    private const char FieldSep = '|';
    private const char MaterialSep = ';';
    private const char AmountSep = ':';
    private const int FieldCount = 4;
    private const int PairParts = 2;
    private const int CountField = 2;
    private const int MaterialsField = 3;

    internal static string Encode(IList<CargoLine> lines)
    {
        var sb = new StringBuilder();
        int written = 0;
        if (lines != null)
        {
            foreach (CargoLine line in lines)
            {
                if (written >= MaxLines)
                {
                    break;
                }

                if (written > 0)
                {
                    sb.Append(LineSep);
                }

                AppendLine(sb, line);
                written++;
            }
        }

        string text = sb.ToString();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoReportCodec.Encode", RuleLog.StatusSeconds,
                $"CargoReportCodec.Encode: returns {text.Length} chars - lines={lines?.Count ?? 0}, written={written}");
        }

        return text;
    }

    /// <summary>
    ///     The cargo lines in <paramref name="text" />; <paramref name="skipped" /> counts the broken ones.
    /// </summary>
    internal static List<CargoLine> Decode(string text, out int skipped)
    {
        var lines = new List<CargoLine>();
        skipped = 0;
        string[] raw = string.IsNullOrEmpty(text) ? Array.Empty<string>() : text.Split(LineSep);
        foreach (string r in raw)
        {
            CargoLine line = lines.Count < MaxLines ? ParseLine(r) : null;
            if (line == null)
            {
                skipped++;
            }
            else
            {
                lines.Add(line);
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoReportCodec.Decode", RuleLog.StatusSeconds,
                $"CargoReportCodec.Decode: returns {lines.Count} lines - chars={text?.Length ?? 0}, skipped={skipped}");
        }

        return lines;
    }

    /// <summary>A name with every separator replaced by '_' (it can't break the line apart).</summary>
    internal static string Clean(string name)
    {
        string s = name ?? "";
        foreach (char c in new[] { LineSep, FieldSep, MaterialSep, AmountSep, '\r' })
        {
            s = s.Replace(c, '_');
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoReportCodec.Clean", RuleLog.StatusSeconds,
                $"CargoReportCodec.Clean: returns {s} - name={name}");
        }

        return s;
    }

    private static void AppendLine(StringBuilder sb, CargoLine line)
    {
        sb.Append(Clean(line.Piece)).Append(FieldSep).Append(Clean(line.PieceToken)).Append(FieldSep)
            .Append(line.Count.ToString(CultureInfo.InvariantCulture)).Append(FieldSep);
        for (int i = 0; i < line.Materials.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(MaterialSep);
            }

            sb.Append(Clean(line.Materials[i].Token)).Append(AmountSep)
                .Append(line.Materials[i].Amount.ToString(CultureInfo.InvariantCulture));
        }

        RuleLog.Every("CargoReportCodec.AppendLine", RuleLog.StatusSeconds,
            $"CargoReportCodec.AppendLine: piece={line.Piece}, materials={line.Materials.Count}");
    }

    private static CargoLine ParseLine(string raw)
    {
        string[] f = raw.Split(FieldSep);
        CargoLine line = null;
        if (f.Length == FieldCount && f[0].Length > 0 && TryCount(f[CountField], out int count) &&
            TryMaterials(f[MaterialsField], out List<MaterialAmount> materials))
        {
            line = new CargoLine(f[0], f[1], count, materials);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("CargoReportCodec.ParseLine", RuleLog.StatusSeconds,
                $"CargoReportCodec.ParseLine: returns {(line != null ? line.Piece : "<broken>")} - fields={f.Length}");
        }

        return line;
    }

    private static bool TryCount(string s, out int count)
    {
        bool ok = int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out count) && count > 0;
        RuleLog.Every("CargoReportCodec.TryCount", RuleLog.StatusSeconds,
            $"CargoReportCodec.TryCount: returns {ok} - s={s}");
        return ok;
    }

    private static bool TryMaterials(string s, out List<MaterialAmount> materials)
    {
        materials = new List<MaterialAmount>();
        bool ok = true;
        foreach (string part in s.Length == 0 ? Array.Empty<string>() : s.Split(MaterialSep))
        {
            // One statement per check (no 'out' inside a chained condition): Stryker can mutate each of them.
            string[] kv = part.Split(AmountSep);
            bool shaped = kv.Length == PairParts && kv[0].Length > 0;
            int amount = 0;
            bool counted = shaped && TryCount(kv[1], out amount);
            if (!counted)
            {
                ok = false;
                break;
            }

            materials.Add(new MaterialAmount(kv[0], amount));
        }

        RuleLog.Every("CargoReportCodec.TryMaterials", RuleLog.StatusSeconds,
            $"CargoReportCodec.TryMaterials: returns {ok} - parts={materials.Count}");
        return ok;
    }
}
