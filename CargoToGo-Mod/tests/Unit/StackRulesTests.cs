// StackRulesTests.cs - unit tests of StackRules: cargos of the same piece sharing a slot.

using CargoToGo.Features.Packing.Domain;
using FsCheck;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     Stacking (2.1.0): the stack size stays between 1 and 100, a cargo fits into an empty slot or a matching stack
///     with room, and a stack never reports negative room.
/// </summary>
[TestFixture]
public class StackRulesTests
{
    [TestCase(-5, 1)]
    [TestCase(0, 1)]
    [TestCase(1, 1)]
    [TestCase(10, 10)]
    [TestCase(100, 100)]
    [TestCase(101, 100)]
    public void StackSize_IsClampedTo1To100(int configured, int expected)
    {
        Assert.That(StackRules.StackSize(configured), Is.EqualTo(expected));
    }

    [TestCase(true, 0, true, TestName = "empty slot, no stack")]
    [TestCase(false, 3, true, TestName = "full inventory, a matching stack has room")]
    [TestCase(false, 0, false, TestName = "full inventory, matching stacks are full")]
    [TestCase(true, 5, true, TestName = "both")]
    public void HasRoom_EmptySlotOrMatchingStack(bool emptySlot, int free, bool expected)
    {
        Assert.That(StackRules.HasRoom(emptySlot, free), Is.EqualTo(expected));
    }

    [TestCase(3, 10, 7)]
    [TestCase(10, 10, 0)]
    [TestCase(12, 10, 0)]
    public void FreeIn_IsWhatTheStackCanStillTake(int stack, int size, int expected)
    {
        Assert.That(StackRules.FreeIn(stack, size), Is.EqualTo(expected));
    }

    [Test]
    public void FreeIn_NeverNegative_AndNeverMoreThanTheSize()
    {
        Prop.ForAll(Gen.Choose(0, 200).ToArbitrary(), Gen.Choose(1, 100).ToArbitrary(),
                (stack, size) => StackRules.FreeIn(stack, size) >= 0 && StackRules.FreeIn(stack, size) <= size)
            .QuickCheckThrowOnFailure();
    }
}
