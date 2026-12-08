// PackPlanLoggingTests.cs - checks that PackPlan writes its debug lines when debug logging is on.

using System.Collections.Generic;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     PROJECT_RULES 8: with debug logging on, every PackPlan method says what it got and what it returns. The other
///     unit tests run with RuleLog unconnected (nothing written); these connect a sink and read the lines back.
/// </summary>
[TestFixture]
public class PackPlanLoggingTests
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
    public void DebugOn_EveryMethodLogsItsResult()
    {
        int[] none = PackPlan.Allocate(null, 5);
        int[] split = PackPlan.Allocate(new[] { 2, 3 }, 4);
        bool covered = PackPlan.Covers(new[] { 2, 3 }, 4);
        int left = PackPlan.Shortfall(5, new[] { 2, 0, -1 });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(none, Is.Empty);
            Assert.That(split, Is.EqualTo(new[] { 2, 2 }));
            Assert.That(covered, Is.True);
            Assert.That(left, Is.EqualTo(3));
            Assert.That(_lines, Has.Some.StartsWith("PackPlan.Allocate: returns"));
            Assert.That(_lines, Has.Some.StartsWith("PackPlan.Covers: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("PackPlan.ReachesWanted: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("PackPlan.Shortfall: returns 3"));
        }
    }

    [Test]
    public void DebugOff_NothingIsWritten()
    {
        RuleLog.DebugOn = () => false;

        PackPlan.Allocate(new[] { 1 }, 1);

        Assert.That(_lines, Is.Empty);
    }
}
