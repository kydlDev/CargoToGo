// SourceRulesTests.cs - unit tests of SourceRules: which containers may hand materials to a cargo.

using CargoToGo.Features.Packing.Domain;

namespace CargoToGo.Tests.Unit;

/// <summary>
///     Chests, carts and ships as material sources (2.0.3): a cart or ship counts only with IncludeCartsAndShips, and
///     never while somebody else pulls the cart.
/// </summary>
[TestFixture]
public class SourceRulesTests
{
    private static ContainerFacts Chest(bool networked, bool gravestone, bool inUse, bool access)
    {
        return new ContainerFacts(networked, gravestone, inUse, false, false, access);
    }

    private static ContainerFacts Vehicle(bool vehicleInUse, bool inUse)
    {
        return new ContainerFacts(true, false, inUse, true, vehicleInUse, true);
    }

    [Test]
    public void Chest_FreeAndOpenToThePlayer_IsUsable()
    {
        Assert.That(SourceRules.IsUsable(Chest(true, false, false, true), false), Is.True);
    }

    [TestCase(false, false, false, true, TestName = "not networked")]
    [TestCase(true, true, false, true, TestName = "gravestone")]
    [TestCase(true, false, true, true, TestName = "somebody has it open")]
    [TestCase(true, false, false, false, TestName = "private chest of another player")]
    public void Chest_Blocked_IsNotUsable(bool networked, bool gravestone, bool inUse, bool access)
    {
        Assert.That(SourceRules.IsUsable(Chest(networked, gravestone, inUse, access), true), Is.False);
    }

    [Test]
    public void CartOrShip_WithTheSetting_IsUsable()
    {
        Assert.That(SourceRules.IsUsable(Vehicle(false, false), true), Is.True);
    }

    [Test]
    public void CartOrShip_WithoutTheSetting_IsNotUsable()
    {
        Assert.That(SourceRules.IsUsable(Vehicle(false, false), false), Is.False);
    }

    [Test]
    public void Cart_SomebodyElsePulls_IsNotUsable()
    {
        Assert.That(SourceRules.IsUsable(Vehicle(true, false), true), Is.False);
    }

    [Test]
    public void CartOrShip_StorageOpenBySomebody_IsNotUsable()
    {
        Assert.That(SourceRules.IsUsable(Vehicle(false, true), true), Is.False);
    }

    [Test]
    public void Facts_Summary_NamesEveryFact()
    {
        var facts = new ContainerFacts(true, false, true, false, true, false);

        Assert.That(facts.Summary, Is.EqualTo(
            "networked=True, gravestone=False, inUse=True, vehicle=False, vehicleInUse=True, access=False"));
    }

    [Test]
    public void Chest_IgnoresTheVehicleSetting()
    {
        ContainerFacts chest = Chest(true, false, false, true);
        Assert.That(SourceRules.IsUsable(chest, false), Is.EqualTo(SourceRules.IsUsable(chest, true)));
    }
}
