// RulesLoggingTests.cs - checks that the stacking, source and admin-view rules write their debug lines.

using System.Collections.Generic;
using CargoToGo.Core;
using CargoToGo.Features.AdminView.Domain;
using CargoToGo.Features.Packing.Domain;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     PROJECT_RULES 8: with debug logging on, every rule of StackRules, SourceRules, AdminViewRules and the cargo
///     codec says what it got and what it returns. The other unit tests run with RuleLog unconnected; these connect a
///     sink and read the lines back (one call per method: RuleLog throttles a key to one line every 2 s).
/// </summary>
[TestFixture]
public class RulesLoggingTests
{
    [SetUp]
    public void ConnectLog()
    {
        _lines.Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
    }

    [TearDown]
    public void DisconnectLog()
    {
        RuleLog.Sink = null;
        RuleLog.DebugOn = null;
    }

    private readonly List<string> _lines = new();

    [Test]
    public void DebugOn_StackRulesLogTheirResults()
    {
        int size = StackRules.StackSize(150);
        bool room = StackRules.HasRoom(false, 2);
        int free = StackRules.FreeIn(4, 10);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(size, Is.EqualTo(StackRules.MaxStackSize));
            Assert.That(room, Is.True);
            Assert.That(free, Is.EqualTo(6));
            Assert.That(_lines, Has.Some.StartsWith("StackRules.StackSize: returns 100 - configured=150"));
            Assert.That(_lines, Has.Some.StartsWith("StackRules.HasRoom: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("StackRules.FreeIn: returns 6 - stack=4, stackSize=10"));
        }
    }

    [Test]
    public void DebugOn_SourceRulesLogTheFacts()
    {
        var facts = new ContainerFacts(true, false, false, true, false, true);
        bool usable = SourceRules.IsUsable(facts, true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usable, Is.True);
            Assert.That(_lines, Has.Some.StartsWith("ContainerFacts.ContainerFacts(networked=True"));
            Assert.That(_lines, Has.Some.StartsWith("SourceRules.IsUsable: returns True"));
        }
    }

    [Test]
    public void DebugOn_AdminViewRulesLogTheirResults()
    {
        bool answer = AdminViewRules.MayAnswer(true, false, true);
        bool due = AdminViewRules.ShouldRequest(10d, -1d, AdminViewRules.RequestInterval);
        bool accept = AdminViewRules.AcceptReport(true, 12d, 10d, AdminViewRules.AnswerWindow);
        bool stale = AdminViewRules.IsStale(40d, 10d, AdminViewRules.StaleAfter);
        string text = AdminViewRules.ContentsText(new List<MaterialAmount> { new("$item_wood", 1) }, 2, null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(answer && due && accept && stale, Is.True);
            Assert.That(text, Is.EqualTo("$item_wood x2"));
            Assert.That(_lines, Has.Some.StartsWith("AdminViewRules.MayAnswer: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("AdminViewRules.ShouldRequest: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("AdminViewRules.AcceptReport: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("AdminViewRules.IsStale: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("AdminViewRules.ContentsText: returns $item_wood x2"));
        }
    }

    [Test]
    public void DebugOn_CodecLogsEncodeAndDecode()
    {
        var lines = new List<CargoLine>
        {
            new("wood_floor", "$piece_woodfloor", 2, new List<MaterialAmount> { new("$item_wood", 2) })
        };

        List<CargoLine> back = CargoReportCodec.Decode(CargoReportCodec.Encode(lines), out int skipped);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(back, Has.Count.EqualTo(1));
            Assert.That(skipped, Is.Zero);
            Assert.That(_lines, Has.Some.StartsWith("CargoLine(piece=wood_floor"));
            Assert.That(_lines, Has.Some.StartsWith("CargoReportCodec.Encode: returns"));
            Assert.That(_lines, Has.Some.StartsWith("CargoReportCodec.Clean: returns"));
            Assert.That(_lines, Has.Some.StartsWith("CargoReportCodec.ParseLine: returns wood_floor"));
            Assert.That(_lines, Has.Some.StartsWith("CargoReportCodec.Decode: returns 1 lines"));
        }
    }

    [Test]
    public void DebugOff_NothingIsWritten()
    {
        RuleLog.DebugOn = () => false;

        StackRules.FreeIn(1, 2);
        AdminViewRules.IsStale(1d, 0d, 1d);

        Assert.That(_lines, Is.Empty);
    }
}
