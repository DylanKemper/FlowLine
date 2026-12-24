using FlowLine.Core.Items;
using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;
using FlowLine.Web.State;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class CalculatorStateTests
{
    private const double Tolerance = 1e-9;
    private const string Press = "mechanical-press";
    private const string IronSheetRecipe = "create:pressing/iron_ingot";

    // The catalogs never change after loading, so all tests can share them.
    private static readonly MachineCatalog Machines = new();
    private static readonly RecipeCatalog Recipes = new();

    private static CalculatorState NewState() => new(Machines, Recipes, new Planner(Machines, Recipes));

    // ---- Starting point ----

    [TestMethod]
    public void NewState_PicksTheMechanicalPress()
    {
        var state = NewState();

        Assert.AreEqual(Press, state.Machine.Id);
    }

    [TestMethod]
    public void NewState_ListsThePressRecipes_AndPicksTheFirst()
    {
        var state = NewState();

        Assert.HasCount(8, state.Recipes);
        Assert.IsTrue(state.Recipes.All(r => r.Machine == Press));
        Assert.AreEqual(state.Recipes[0], state.Recipe);
    }

    [TestMethod]
    public void NewState_AsksForOnePerSecond_WithOnePress()
    {
        var state = NewState();

        Assert.AreEqual(CalculatorMode.Target, state.Mode);
        Assert.AreEqual(1.0, state.TargetPerSecond, Tolerance);
        Assert.AreEqual(1, state.MachineCount);
        Assert.AreEqual(113, state.Rpm);
        Assert.AreEqual(1.0, state.Plan.Output.PerSecond, Tolerance);
        Assert.AreEqual(904, state.Plan.TotalStress, Tolerance);
        Assert.IsNull(state.Warning);
    }

    // ---- Target rate ----

    [TestMethod]
    [DataRow(0.5, 53)]
    [DataRow(1.0, 113)]
    [DataRow(1.5, 183)]
    public void SetTarget_FindsTheLowestRpmThatReachesIt(double perSecond, int expectedRpm)
    {
        var state = NewState();

        state.SetTarget(perSecond);

        Assert.AreEqual(CalculatorMode.Target, state.Mode);
        Assert.AreEqual(perSecond, state.TargetPerSecond, Tolerance);
        Assert.AreEqual(expectedRpm, state.Rpm);
        Assert.IsGreaterThanOrEqualTo(perSecond - Tolerance, state.Plan.Output.PerSecond);
    }

    [TestMethod]
    public void SetTarget_AsksForTheRecipesOutputItem()
    {
        var state = NewState();
        state.SelectRecipe(IronSheetRecipe);

        state.SetTarget(1.0);

        Assert.AreEqual(new ItemId("create:iron_sheet"), state.Plan.Output.Item);
    }

    [TestMethod]
    public void SetTarget_MoreThanOnePressCanMake_WarnsAndSuggestsTwo()
    {
        var state = NewState();

        state.SetTarget(2.0);

        Assert.AreEqual(256, state.Rpm);
        Assert.AreEqual(1, state.MachineCount);
        Assert.IsNotNull(state.Warning);
        Assert.AreEqual(PlanWarnings.NeedsMoreMachines, state.Warning.Code);
        Assert.AreEqual(2, state.Warning.SuggestedCount);
    }

    [TestMethod]
    [DataRow(-1.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void SetTarget_Invalid_Throws_AndChangesNothing(double perSecond)
    {
        var state = NewState();
        var changes = CountChanges(state);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SetTarget(perSecond));

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    // ---- Fixed RPM ----

    [TestMethod]
    public void SetRpm_SwitchesToSpeedMode_AndWorksOutTheRate()
    {
        var state = NewState();

        state.SetRpm(256);

        Assert.AreEqual(CalculatorMode.Speed, state.Mode);
        Assert.AreEqual(256, state.Rpm);
        Assert.AreEqual(20.0 / 11, state.Plan.Output.PerSecond, Tolerance);
        Assert.AreEqual(2048, state.Plan.TotalStress, Tolerance);
        Assert.IsNull(state.Warning);
    }

    [TestMethod]
    public void SetRpm_Zero_MakesNothing_AndWarns()
    {
        var state = NewState();

        state.SetRpm(0);

        Assert.AreEqual(0, state.Plan.Output.PerSecond, Tolerance);
        Assert.IsNotNull(state.Warning);
        Assert.AreEqual(PlanWarnings.BelowMinimumRpm, state.Warning.Code);
    }

    [TestMethod]
    public void SetTarget_AfterSetRpm_SwitchesBackToTargetMode()
    {
        var state = NewState();
        state.SetRpm(256);

        state.SetTarget(1.0);

        Assert.AreEqual(CalculatorMode.Target, state.Mode);
        Assert.AreEqual(113, state.Rpm);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(257)]
    public void SetRpm_OutOfRange_Throws_AndChangesNothing(int rpm)
    {
        var state = NewState();
        var changes = CountChanges(state);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SetRpm(rpm));

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    // ---- Number of machines (decision D8) ----

    [TestMethod]
    public void SetCount_InTargetMode_KeepsTheTarget_AndLowersTheRpm()
    {
        var state = NewState();
        state.SetTarget(2.0);

        state.SetCount(2);

        Assert.AreEqual(CalculatorMode.Target, state.Mode);
        Assert.AreEqual(2, state.MachineCount);
        Assert.AreEqual(113, state.Rpm);
        Assert.AreEqual(2.0, state.Plan.Output.PerSecond, Tolerance);
        Assert.AreEqual(1808, state.Plan.TotalStress, Tolerance);
        Assert.IsNull(state.Warning);
    }

    [TestMethod]
    public void SetCount_InSpeedMode_KeepsTheRpm_AndMultipliesTheRate()
    {
        var state = NewState();
        state.SetRpm(128);

        state.SetCount(3);

        Assert.AreEqual(CalculatorMode.Speed, state.Mode);
        Assert.AreEqual(128, state.Rpm);
        Assert.AreEqual(3 * 20.0 / 19, state.Plan.Output.PerSecond, Tolerance);
        Assert.AreEqual(3072, state.Plan.TotalStress, Tolerance);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void SetCount_BelowOne_Throws_AndChangesNothing(int count)
    {
        var state = NewState();
        var changes = CountChanges(state);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SetCount(count));

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    [TestMethod]
    public void UseSuggestedCount_SetsTheCountTheWarningSuggests()
    {
        var state = NewState();
        state.SetTarget(2.0);

        state.UseSuggestedCount();

        Assert.AreEqual(2, state.MachineCount);
        Assert.AreEqual(113, state.Rpm);
        Assert.IsNull(state.Warning);
    }

    [TestMethod]
    public void UseSuggestedCount_WithNoWarning_DoesNothing()
    {
        var state = NewState();
        var changes = CountChanges(state);

        state.UseSuggestedCount();

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    // ---- Picking a recipe or machine ----

    [TestMethod]
    public void SelectRecipe_KeepsTheTarget_ForTheNewItem()
    {
        var state = NewState();
        state.SetTarget(1.5);

        state.SelectRecipe(IronSheetRecipe);

        Assert.AreEqual(IronSheetRecipe, state.Recipe.Id);
        Assert.AreEqual(1.5, state.TargetPerSecond, Tolerance);
        Assert.AreEqual(183, state.Rpm);
        Assert.AreEqual(new ItemId("create:iron_sheet"), state.Plan.Output.Item);
    }

    [TestMethod]
    public void SelectRecipe_Unknown_Throws_AndChangesNothing()
    {
        var state = NewState();
        var changes = CountChanges(state);

        Assert.ThrowsExactly<ArgumentException>(() => state.SelectRecipe("create:pressing/not_a_thing"));

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    [TestMethod]
    public void SelectMachine_PicksItsFirstRecipe_AndOneMachine()
    {
        var state = NewState();
        state.SelectRecipe(IronSheetRecipe);
        state.SetCount(3);

        state.SelectMachine(Press);

        Assert.AreEqual(Press, state.Machine.Id);
        Assert.AreEqual(state.Recipes[0], state.Recipe);
        Assert.AreEqual(1, state.MachineCount);
    }

    [TestMethod]
    public void SelectMachine_Unknown_Throws_AndChangesNothing()
    {
        var state = NewState();
        var changes = CountChanges(state);

        Assert.ThrowsExactly<ArgumentException>(() => state.SelectMachine("not-a-machine"));

        AssertStillTheStartingSetup(state);
        Assert.AreEqual(0, changes());
    }

    // ---- Telling the page to redraw ----

    [TestMethod]
    public void EverySuccessfulChange_RaisesChangedOnce()
    {
        var state = NewState();
        var changes = CountChanges(state);

        state.SetTarget(1.5);
        Assert.AreEqual(1, changes());

        state.SetRpm(128);
        Assert.AreEqual(2, changes());

        state.SetCount(2);
        Assert.AreEqual(3, changes());

        state.SelectRecipe(IronSheetRecipe);
        Assert.AreEqual(4, changes());

        state.SelectMachine(Press);
        Assert.AreEqual(5, changes());
    }

    // ---- Helpers ----

    /// <summary>Subscribes to Changed and returns a function that says how many times it was raised.</summary>
    private static Func<int> CountChanges(CalculatorState state)
    {
        var count = 0;
        state.Changed += () => count++;
        return () => count;
    }

    private static void AssertStillTheStartingSetup(CalculatorState state)
    {
        Assert.AreEqual(CalculatorMode.Target, state.Mode);
        Assert.AreEqual(1.0, state.TargetPerSecond, Tolerance);
        Assert.AreEqual(1, state.MachineCount);
        Assert.AreEqual(113, state.Rpm);
        Assert.AreEqual(state.Recipes[0], state.Recipe);
    }
}
