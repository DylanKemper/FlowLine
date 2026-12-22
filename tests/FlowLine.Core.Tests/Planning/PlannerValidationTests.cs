using FlowLine.Core.Items;
using FlowLine.Core.Planning;

using static FlowLine.Core.Tests.Planning.PlannerTestData;

namespace FlowLine.Core.Tests.Planning;

/// <summary>
/// Requests the UI should never send throw. Valid requests that can't be met
/// come back as warnings instead (see the other planner tests).
/// </summary>
[TestClass]
public class PlannerValidationTests
{
    private static readonly Stage Good = new("fake-scaling", Basic, FixedRpm: 100);

    [TestMethod]
    public void NoStages_Fails()
    {
        Assert.ThrowsExactly<ArgumentException>(() => TestPlanner.Plan(new Chain([], new FixedSpeeds())));
    }

    [TestMethod]
    public void MoreThanOneStage_IsNotSupportedUntilMilestone2()
    {
        Assert.ThrowsExactly<NotSupportedException>(() => TestPlanner.Plan(new Chain([Good, Good], new FixedSpeeds())));
    }

    [TestMethod]
    public void UnknownMachine_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(
            () => PlanOne(new Stage("mechanical-drill", Basic, FixedRpm: 100), new FixedSpeeds()));

        Assert.Contains("mechanical-drill", ex.Message);
    }

    [TestMethod]
    public void UnknownRecipe_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(
            () => PlanOne(new Stage("fake-scaling", "test:scaling/missing", FixedRpm: 100), new FixedSpeeds()));

        Assert.Contains("test:scaling/missing", ex.Message);
    }

    [TestMethod]
    public void RecipeForAnotherMachine_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(
            () => PlanOne(new Stage("fake-scaling", Fixed, FixedRpm: 100), new FixedSpeeds()));

        Assert.Contains(Fixed, ex.Message);
    }

    [TestMethod]
    public void TargetItemTheRecipeDoesntMake_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => PlanOne(Good, new TargetRate(A, 1)));

        Assert.Contains("test:a", ex.Message);
    }

    [TestMethod]
    [DataRow(-1.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void TargetRateNotAPositiveNumber_Fails(double rate)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PlanOne(Good, new TargetRate(B, rate)));
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(257)]
    public void FixedRpmOutside0To256_Fails(int rpm)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PlanOne(new Stage("fake-scaling", Basic, FixedRpm: rpm), new FixedSpeeds()));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void FixedCountBelowOne_Fails(int count)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PlanOne(new Stage("fake-scaling", Basic, FixedRpm: 100, FixedCount: count), new FixedSpeeds()));
    }

    [TestMethod]
    public void FixedSpeeds_ForAMachineThatScalesWithRpm_NeedsAnRpm()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => PlanOne(new Stage("fake-scaling", Basic), new FixedSpeeds()));
    }

    [TestMethod]
    public void SettingOutOfRange_Fails()
    {
        var stage = new Stage("fake-scaling", Basic, Settings(("speed", "9")), FixedRpm: 100);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PlanOne(stage, new FixedSpeeds()));
    }

    [TestMethod]
    public void UnknownSetting_Fails()
    {
        var stage = new Stage("fake-scaling", Basic, Settings(("colour", "red")), FixedRpm: 100);

        Assert.ThrowsExactly<ArgumentException>(() => PlanOne(stage, new FixedSpeeds()));
    }

    [TestMethod]
    public void TargetRate_ForUnusedItemId_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(
            () => PlanOne(Good, new TargetRate(new ItemId("minecraft:dirt"), 1)));

        Assert.Contains("minecraft:dirt", ex.Message);
    }
}
