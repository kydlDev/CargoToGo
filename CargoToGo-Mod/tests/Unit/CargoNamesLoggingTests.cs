// CargoNamesLoggingTests.cs - checks that CargoNames writes its debug lines when debug logging is on.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CargoToGo.Core;
using CargoToGo.Features.Packing.Domain;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     PROJECT_RULES 8 for the cargo names: every method says what it got and what it returns (per-file limit 85 %,
///     user 2026-12-22).
/// </summary>
[TestFixture]
public class CargoNamesLoggingTests
{
    private readonly List<string> _lines = new();
    private Func<bool> _oldDebugOn;
    private Action<string> _oldSink;

    [SetUp]
    public void Capture()
    {
        _oldSink = RuleLog.Sink;
        _oldDebugOn = RuleLog.DebugOn;
        _lines.Clear();
        RuleLog.Sink = _lines.Add;
        RuleLog.DebugOn = () => true;
        // the pacing of RuleLog is shared by the whole run: a line another test wrote a moment ago would be left out
        ((IDictionary)typeof(RuleLog).GetField("LastWritten", BindingFlags.NonPublic | BindingFlags.Static)
            .GetValue(null)).Clear();
    }

    [TearDown]
    public void Back()
    {
        RuleLog.Sink = _oldSink;
        RuleLog.DebugOn = _oldDebugOn;
    }

    [Test]
    public void DebugOn_EveryMethodLogsItsResult()
    {
        string cargo = CargoNames.CargoFor("piece_chest");
        string piece = CargoNames.PieceOf(cargo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(piece, Is.EqualTo("piece_chest"));
            Assert.That(_lines, Has.Some.StartsWith("CargoNames.CargoFor(piecePrefab=piece_chest)"));
            Assert.That(_lines, Has.Some.StartsWith("CargoNames.CargoFor: returns CC_Cargo_piece_chest"));
            Assert.That(_lines, Has.Some.StartsWith("CargoNames.IsCargo: returns True"));
            Assert.That(_lines, Has.Some.StartsWith("CargoNames.PieceOf: returns piece_chest"));
        }
    }
}
