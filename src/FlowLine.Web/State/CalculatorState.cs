using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

namespace FlowLine.Web.State;

/// <summary>Whether the player last typed a rate or an RPM.</summary>
public enum CalculatorMode
{
    Target,
    Speed,
}

// STUB: replace with the real implementation. Every member throws until then.
public sealed class CalculatorState
{
    public CalculatorState(MachineCatalog machines, RecipeCatalog recipes, Planner planner)
    {
        _ = (machines, recipes, planner);
    }

    public event Action? Changed;

    public IMachine Machine => throw new NotImplementedException();

    public IReadOnlyList<Recipe> Recipes => throw new NotImplementedException();

    public Recipe Recipe => throw new NotImplementedException();

    public CalculatorMode Mode => throw new NotImplementedException();

    public double TargetPerSecond => throw new NotImplementedException();

    public int MachineCount => throw new NotImplementedException();

    public Plan Plan => throw new NotImplementedException();

    public int Rpm => throw new NotImplementedException();

    public PlanWarning? Warning => throw new NotImplementedException();

    public void SelectMachine(string machineId) => throw new NotImplementedException();

    public void SelectRecipe(string recipeId) => throw new NotImplementedException();

    public void SetTarget(double perSecond) => throw new NotImplementedException();

    public void SetRpm(int rpm) => throw new NotImplementedException();

    public void SetCount(int count) => throw new NotImplementedException();

    public void UseSuggestedCount() => throw new NotImplementedException();

    private void Unused() => Changed?.Invoke();
}
