// AdminViewRulesTests.cs - unit tests of the admin view: who gets an answer, the request throttle, the cargo codec.

using System.Collections.Generic;
using CargoToGo.Features.AdminView.Domain;
using FsCheck;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     Admin view (user 2026-12-08): only the server or an admin gets a player's cargo list, requests are throttled,
///     answers count only shortly after asking, and the cargo list survives the trip through its text form - broken
///     text from another client is skipped, never thrown on.
/// </summary>
[TestFixture]
public class AdminViewRulesTests
{
    [TestCase(true, true, false, true, TestName = "server asks")]
    [TestCase(true, false, true, true, TestName = "listed admin asks")]
    [TestCase(true, false, false, false, TestName = "plain player asks - refused")]
    [TestCase(false, true, true, false, TestName = "mod off - never answers")]
    public void MayAnswer_OnlyServerOrAdmin(bool modOn, bool server, bool admin, bool expected)
    {
        Assert.That(AdminViewRules.MayAnswer(modOn, server, admin), Is.EqualTo(expected));
    }

    [TestCase(10d, -1d, true, TestName = "never asked")]
    [TestCase(10d, 6d, false, TestName = "asked 4 s ago")]
    [TestCase(10d, 5d, true, TestName = "asked 5 s ago")]
    public void ShouldRequest_Every5Seconds(double now, double last, bool expected)
    {
        Assert.That(AdminViewRules.ShouldRequest(now, last, AdminViewRules.RequestInterval), Is.EqualTo(expected));
    }

    [TestCase(true, 20d, 10d, true, TestName = "admin, asked 10 s ago")]
    [TestCase(true, 30d, 10d, false, TestName = "admin, asked 20 s ago - too late")]
    [TestCase(true, 20d, -1d, false, TestName = "admin never asked - pushed list ignored")]
    [TestCase(false, 20d, 19d, false, TestName = "not an admin")]
    [TestCase(true, 5d, 10d, false, TestName = "answer older than the request")]
    public void AcceptReport_OnlyRightAfterAsking(bool admin, double now, double last, bool expected)
    {
        Assert.That(AdminViewRules.AcceptReport(admin, now, last, AdminViewRules.AnswerWindow),
            Is.EqualTo(expected));
    }

    [TestCase(30d, 5d, true)]
    [TestCase(20d, 5d, false)]
    public void IsStale_After20Seconds(double now, double received, bool expected)
    {
        Assert.That(AdminViewRules.IsStale(now, received, AdminViewRules.StaleAfter), Is.EqualTo(expected));
    }

    [Test]
    public void ContentsText_MultipliesByTheStack()
    {
        var mats = new List<MaterialAmount> { new("$item_wood", 2), new("$item_stone", 1) };
        Assert.That(AdminViewRules.ContentsText(mats, 3, t => t.TrimStart('$')),
            Is.EqualTo("item_wood x6, item_stone x3"));
    }

    [Test]
    public void ContentsText_NoMaterials_IsADash()
    {
        Assert.That(AdminViewRules.ContentsText(new List<MaterialAmount>(), 2, null), Is.EqualTo("-"));
    }

    [Test]
    public void Codec_RoundTripsTheCargoList()
    {
        var lines = new List<CargoLine>
        {
            new("wood_floor", "$piece_woodfloor", 2, new List<MaterialAmount> { new("$item_wood", 2) }),
            new("piece_chest", "$piece_chest", 1,
                new List<MaterialAmount> { new("$item_wood", 10), new("$item_copper", 1) })
        };

        List<CargoLine> back = CargoReportCodec.Decode(CargoReportCodec.Encode(lines), out int skipped);

        Assert.That(skipped, Is.Zero);
        Assert.That(back, Has.Count.EqualTo(2));
        Assert.That(back[1].Piece, Is.EqualTo("piece_chest"));
        Assert.That(back[1].Count, Is.EqualTo(1));
        Assert.That(back[1].Materials[1].Token, Is.EqualTo("$item_copper"));
        Assert.That(back[0].Materials[0].Amount, Is.EqualTo(2));
    }

    [Test]
    public void Codec_SeparatorsInNamesCannotSplitALine()
    {
        var lines = new List<CargoLine>
        {
            new("evil|piece\nx", "$a;b:c", 1, new List<MaterialAmount> { new("$item|wood", 1) })
        };

        List<CargoLine> back = CargoReportCodec.Decode(CargoReportCodec.Encode(lines), out int skipped);

        Assert.That(skipped, Is.Zero);
        Assert.That(back, Has.Count.EqualTo(1));
        Assert.That(back[0].Piece, Is.EqualTo("evil_piece_x"));
    }

    [TestCase("", 0, 0, TestName = "empty answer = no cargos")]
    [TestCase("wood_floor|$p|2|$item_wood:2", 1, 0, TestName = "one good line")]
    [TestCase("wood_floor|$p|zero|$item_wood:2", 0, 1, TestName = "count not a number")]
    [TestCase("wood_floor|$p|-3|$item_wood:2", 0, 1, TestName = "negative count")]
    [TestCase("wood_floor|$p|2|$item_wood", 0, 1, TestName = "material without amount")]
    [TestCase("only|three|fields", 0, 1, TestName = "too few fields")]
    [TestCase("|$p|2|", 0, 1, TestName = "no piece name")]
    [TestCase("a|$p|1|\ngarbage", 1, 1, TestName = "good line kept, broken one skipped")]
    public void Codec_SkipsBrokenLines(string text, int good, int broken)
    {
        List<CargoLine> back = CargoReportCodec.Decode(text, out int skipped);
        Assert.That(back, Has.Count.EqualTo(good));
        Assert.That(skipped, Is.EqualTo(broken));
    }

    [Test]
    public void Codec_NeverSendsOrReadsMoreThanTheLimit()
    {
        var lines = new List<CargoLine>();
        for (int i = 0; i < CargoReportCodec.MaxLines + 5; i++)
        {
            lines.Add(new CargoLine("p" + i, "", 1, new List<MaterialAmount>()));
        }

        string text = CargoReportCodec.Encode(lines);
        Assert.That(CargoReportCodec.Decode(text, out _), Has.Count.EqualTo(CargoReportCodec.MaxLines));
        Assert.That(CargoReportCodec.Decode(text + "\n" + text, out int skipped),
            Has.Count.EqualTo(CargoReportCodec.MaxLines));
        Assert.That(skipped, Is.EqualTo(CargoReportCodec.MaxLines));
    }

    [Test]
    public void Property_DecodeNeverThrows_AndStaysInsideTheLimit()
    {
        Props.Check(Prop.ForAll(Arb.Default.String(), text =>
        {
            List<CargoLine> back = CargoReportCodec.Decode(text, out int skipped);
            return back.Count <= CargoReportCodec.MaxLines && skipped >= 0;
        }));
    }
}
