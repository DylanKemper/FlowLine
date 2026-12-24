using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;
using FlowLine.Web.State;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class SameRateTests
{
    [TestMethod]
    [DataRow(1.0, 113, 121)]
    [DataRow(1.5, 183, 208)]
    public void SameRateUpToRpm_IsTheLastRpmBeforeTheNextJump(double target, int lowest, int highest)
    {
        var state = NewState();

        state.SetTarget(target);

        Assert.AreEqual(lowest, state.Rpm);
        Assert.AreEqual(highest, state.SameRateUpToRpm);
    }

    [TestMethod]
    public void SameRateUpToRpm_StopsAt256()
    {
        var state = NewState();

        state.SetRpm(256);

        Assert.AreEqual(256, state.SameRateUpToRpm);
    }

    [TestMethod]
    public void SameRateUpToRpm_DoesNotDependOnTheMachineCount()
    {
        var state = NewState();
        state.SetRpm(113);

        state.SetCount(3);

        Assert.AreEqual(121, state.SameRateUpToRpm);
    }

    private static CalculatorState NewState()
    {
        var machines = new MachineCatalog();
        var recipes = new RecipeCatalog();
        return new CalculatorState(machines, recipes, new Planner(machines, recipes));
    }
}
