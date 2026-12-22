using FlowLine.Core.Items;
using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Planning;

/// <summary>
/// The real planner with the real press and the real recipes.json: the calculator's
/// answers for the Mechanical Press, worked out by hand from the formula.
/// </summary>
[TestClass]
public class MechanicalPressPlanningTests
{
    private const double Delta = 1e-9;
    private const string Press = "mechanical-press";
    private const string IronSheetRecipe = "create:pressing/iron_ingot";

    private static readonly ItemId IronIngot = new("minecraft:iron_ingot");
    private static readonly ItemId IronSheet = new("create:iron_sheet");

    private static readonly RecipeCatalog Recipes = new();
    private static readonly Planner Planner = new(new MachineCatalog(), Recipes);

    private static Plan PlanOne(Stage stage, Goal goal) => Planner.Plan(new Chain([stage], goal));

    [TestMethod]
    public void OneSheetPerSecond_Needs113Rpm()
    {
        // At 113 RPM the head speed is 14: 240 ÷ 14 = 17, + 3 = 20 ticks, so exactly 1 press/s.
        // At 112 RPM it's 13: 21 ticks, which falls short.
        var plan = PlanOne(new Stage(Press, IronSheetRecipe, FixedCount: 1), new TargetRate(IronSheet, 1));
        var stage = plan.Stages[0];

        Assert.AreEqual(113, stage.Rpm);
        Assert.AreEqual(1, stage.MachineCount);
        Assert.AreEqual(1.0, plan.Output.PerSecond, Delta);
        Assert.AreEqual(113 * 8, plan.TotalStress, Delta);
        Assert.IsEmpty(stage.Warnings);
    }

    [TestMethod]
    public void TwoSheetsPerSecond_OnePress_RunsFlatOut_AndSuggestsTwo()
    {
        // One press tops out at 20 ÷ 11 ≈ 1.82 presses/s.
        var plan = PlanOne(new Stage(Press, IronSheetRecipe, FixedCount: 1), new TargetRate(IronSheet, 2));
        var stage = plan.Stages[0];

        Assert.AreEqual(256, stage.Rpm);
        Assert.AreEqual(20.0 / 11, plan.Output.PerSecond, Delta);
        var warning = stage.Warnings.Single();
        Assert.AreEqual("needs-more-machines", warning.Code);
        Assert.AreEqual(2, warning.SuggestedCount);
    }

    [TestMethod]
    public void TwoSheetsPerSecond_AnyCount_UsesTwoPressesAt113Rpm()
    {
        var stage = PlanOne(new Stage(Press, IronSheetRecipe), new TargetRate(IronSheet, 2)).Stages[0];

        Assert.AreEqual(2, stage.MachineCount);
        Assert.AreEqual(113, stage.Rpm);
        Assert.AreEqual(2 * 113 * 8, stage.Stress, Delta);
    }

    [TestMethod]
    public void At256Rpm_OnePressMakes109SheetsAMinute()
    {
        var plan = PlanOne(new Stage(Press, IronSheetRecipe, FixedRpm: 256), new FixedSpeeds());
        var stage = plan.Stages[0];

        Assert.AreEqual(IronSheet, plan.Output.Item);
        Assert.AreEqual(109, plan.Output.PerSecond * 60, 1.0);
        Assert.AreEqual(IronIngot, stage.Inputs.Single().Item);
        Assert.AreEqual(plan.Output.PerSecond, stage.Inputs.Single().PerSecond, Delta);
        Assert.AreEqual(256 * 8, stage.Stress, Delta);
    }

    [TestMethod]
    public void RoundTrip_EveryRpm_PlansBackToNoHigherRpmThatStillReachesTheRate()
    {
        for (var rpm = 1; rpm <= RpmSearch.MaxRpm; rpm++)
        {
            var rate = PlanOne(new Stage(Press, IronSheetRecipe, FixedRpm: rpm), new FixedSpeeds()).Output.PerSecond;

            var plan = PlanOne(new Stage(Press, IronSheetRecipe, FixedCount: 1), new TargetRate(IronSheet, rate));

            Assert.IsLessThanOrEqualTo(rpm, plan.Stages[0].Rpm, $"at {rpm} RPM");
            Assert.IsGreaterThanOrEqualTo(rate - Tolerance.Epsilon, plan.Output.PerSecond, $"at {rpm} RPM");
        }
    }

    [TestMethod]
    public void EveryPressingRecipe_CanBePlanned()
    {
        var pressing = Recipes.ForMachine(Press);
        Assert.IsNotEmpty(pressing);

        foreach (var recipe in pressing)
        {
            var plan = PlanOne(new Stage(Press, recipe.Id, FixedRpm: 128), new FixedSpeeds());

            Assert.AreEqual(20.0 / 19, plan.Stages[0].OperationsPerSecond, Delta, recipe.Id);
        }
    }
}
