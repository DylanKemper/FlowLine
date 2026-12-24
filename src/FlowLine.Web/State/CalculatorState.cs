using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

namespace FlowLine.Web.State;

/// <summary>Whether the player last typed a rate or an RPM.</summary>
public enum CalculatorMode
{
    /// <summary>The player asked for a rate; FlowLine finds the RPM.</summary>
    Target,

    /// <summary>The player set the RPM; FlowLine works out the rate.</summary>
    Speed,
}

/// <summary>
/// Everything the calculator page shows, and the only thing that calls the planner.
/// Components call the Set and Select methods, then redraw when <see cref="Changed"/> fires.
/// </summary>
public sealed class CalculatorState
{
    private readonly MachineCatalog machines;
    private readonly RecipeCatalog recipes;
    private readonly Planner planner;

    private Setup setup;

    public CalculatorState(MachineCatalog machines, RecipeCatalog recipes, Planner planner)
    {
        this.machines = machines;
        this.recipes = recipes;
        this.planner = planner;

        var machine = machines.All[0];
        var machineRecipes = recipes.ForMachine(machine.Id);
        setup = new Setup(machine, machineRecipes, machineRecipes[0], CalculatorMode.Target,
            TargetPerSecond: 1.0, FixedRpm: 0, MachineCount: 1);
        Plan = PlanFor(setup);
    }

    /// <summary>Raised after every successful change, so the page can redraw.</summary>
    public event Action? Changed;

    public IMachine Machine => setup.Machine;

    /// <summary>The recipes the current machine can make.</summary>
    public IReadOnlyList<Recipe> Recipes => setup.Recipes;

    public Recipe Recipe => setup.Recipe;

    public CalculatorMode Mode => setup.Mode;

    /// <summary>The rate the player last asked for, in items per second.</summary>
    public double TargetPerSecond => setup.TargetPerSecond;

    public int MachineCount => setup.MachineCount;

    /// <summary>The planner's answer for the current setup.</summary>
    public Plan Plan { get; private set; }

    /// <summary>The RPM to set: the one the player typed, or the one the planner found.</summary>
    public int Rpm => Plan.Stages[0].Rpm;

    /// <summary>The highest RPM that still gives the same rate. Machines speed up in jumps, so it can be above <see cref="Rpm"/>.</summary>
    public int SameRateUpToRpm
    {
        get
        {
            var rate = RateOfOneAt(Rpm);
            var highest = Rpm;
            while (highest < RpmSearch.MaxRpm && RateOfOneAt(highest + 1) <= rate + Tolerance.Epsilon)
            {
                highest++;
            }

            return highest;
        }
    }

    /// <summary>The first warning for the calculator's one stage, or null if there is none.</summary>
    public PlanWarning? Warning => Plan.Stages[0].Warnings.Count > 0 ? Plan.Stages[0].Warnings[0] : null;

    public void SelectMachine(string machineId)
    {
        var machine = machines.Find(machineId)
            ?? throw new ArgumentException($"There's no machine called '{machineId}'.", nameof(machineId));
        var machineRecipes = recipes.ForMachine(machine.Id);
        if (machineRecipes.Count == 0)
        {
            throw new ArgumentException($"'{machineId}' has no recipes.", nameof(machineId));
        }

        Apply(setup with { Machine = machine, Recipes = machineRecipes, Recipe = machineRecipes[0], MachineCount = 1 });
    }

    public void SelectRecipe(string recipeId)
    {
        var recipe = recipes.FindRecipe(recipeId);
        if (recipe is null || recipe.Machine != setup.Machine.Id)
        {
            throw new ArgumentException($"'{setup.Machine.Name}' has no recipe called '{recipeId}'.", nameof(recipeId));
        }

        Apply(setup with { Recipe = recipe });
    }

    public void SetTarget(double perSecond) =>
        Apply(setup with { Mode = CalculatorMode.Target, TargetPerSecond = perSecond });

    public void SetRpm(int rpm) =>
        Apply(setup with { Mode = CalculatorMode.Speed, FixedRpm = rpm });

    public void SetCount(int count)
    {
        // In speed mode, keep the RPM the player sees, even if the planner found it.
        Apply(setup with { MachineCount = count, FixedRpm = Rpm });
    }

    /// <summary>Applies the warning's suggested machine count (decision D8). Does nothing without one.</summary>
    public void UseSuggestedCount()
    {
        if (Warning?.SuggestedCount is int count)
        {
            SetCount(count);
        }
    }

    /// <summary>
    /// Plans the new setup first, and only keeps it if the planner accepts it.
    /// If the planner throws, nothing changes and Changed isn't raised.
    /// </summary>
    private void Apply(Setup next)
    {
        var plan = PlanFor(next);
        setup = next;
        Plan = plan;
        Changed?.Invoke();
    }

    private double RateOfOneAt(int rpm) =>
        PlanFor(setup with { Mode = CalculatorMode.Speed, FixedRpm = rpm, MachineCount = 1 }).Output.PerSecond;

    private Plan PlanFor(Setup s)
    {
        var stage = new Stage(
            s.Machine.Id,
            s.Recipe.Id,
            FixedRpm: s.Mode == CalculatorMode.Speed ? s.FixedRpm : null,
            FixedCount: s.MachineCount);

        Goal goal = s.Mode == CalculatorMode.Target
            ? new TargetRate(s.Recipe.Outputs[0].Item, s.TargetPerSecond)
            : new FixedSpeeds();

        return planner.Plan(new Chain([stage], goal));
    }

    /// <summary>One snapshot of what the player chose. Changes make a new copy with <c>with</c>.</summary>
    private sealed record Setup(
        IMachine Machine,
        IReadOnlyList<Recipe> Recipes,
        Recipe Recipe,
        CalculatorMode Mode,
        double TargetPerSecond,
        int FixedRpm,
        int MachineCount);
}
