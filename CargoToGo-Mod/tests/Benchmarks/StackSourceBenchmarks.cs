// StackSourceBenchmarks.cs - benchmarks of the 2.0.3 rules: stacking, container sources and the admin cargo codec.

using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using CargoToGo.Features.AdminView.Domain;
using CargoToGo.Features.Packing.Domain;

namespace CargoToGo.Tests.Benchmarks;

/// <summary>
///     The 2.0.3 rules (rule 30): StackRules walks the matching cargo stacks of the inventory when a cargo is packed,
///     SourceRules is asked once per container in range while the pack chord is held, and the admin page encodes /
///     decodes one cargo list per player every 5 s. Comparison axis: scale (how many stacks, containers, cargo lines).
/// </summary>
// Runs: key press
[MemoryDiagnoser]
public class StackSourceBenchmarks
{
    private ContainerFacts[] _containers;
    private List<CargoLine> _lines;
    private int[] _stacks;
    private string _text;

    [Params(4, 32, 128)] public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(2026);
        _stacks = new int[Count];
        _containers = new ContainerFacts[Count];
        _lines = new List<CargoLine>(Count);
        for (int i = 0; i < Count; i++)
        {
            _stacks[i] = rnd.Next(1, 12);
            _containers[i] = new ContainerFacts(true, rnd.Next(10) == 0, rnd.Next(5) == 0, rnd.Next(3) == 0,
                rnd.Next(4) == 0, rnd.Next(6) != 0);
            _lines.Add(new CargoLine("piece_" + i, "$piece_" + i, rnd.Next(1, 10),
                new List<MaterialAmount> { new("$item_wood", rnd.Next(1, 20)), new("$item_stone", rnd.Next(1, 5)) }));
        }

        _text = CargoReportCodec.Encode(_lines);
    }

    /// <summary>What the matching stacks can still take (a stack size of 10).</summary>
    [Benchmark]
    public int FreeInStacks()
    {
        int size = StackRules.StackSize(10);
        int free = 0;
        foreach (int stack in _stacks)
        {
            free += StackRules.FreeIn(stack, size);
        }

        return StackRules.HasRoom(false, free) ? free : -1;
    }

    /// <summary>How many containers in range may hand materials to a cargo (carts and ships included).</summary>
    [Benchmark]
    public int UsableSources()
    {
        int usable = 0;
        foreach (ContainerFacts facts in _containers)
        {
            usable += SourceRules.IsUsable(facts, true) ? 1 : 0;
        }

        return usable;
    }

    /// <summary>One player's cargo list into its network text.</summary>
    [Benchmark]
    public int EncodeReport()
    {
        return CargoReportCodec.Encode(_lines).Length;
    }

    /// <summary>One player's network text back into cargo lines.</summary>
    [Benchmark]
    public int DecodeReport()
    {
        return CargoReportCodec.Decode(_text, out int skipped).Count + skipped;
    }
}
