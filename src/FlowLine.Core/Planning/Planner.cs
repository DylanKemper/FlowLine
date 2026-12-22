using FlowLine.Core.Items;
using FlowLine.Core.Machines;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Planning;

/// <summary>
/// Works out RPMs, machine counts, rates and stress for a chain (decision A1: one engine
/// for the calculator and, from milestone 2, longer chains). Milestone 1 plans one stage.
/// Requests the UI should never send throw; valid requests that can't be met come back
/// with warnings.
/// </summary>
public sealed class Planner(MachineCatalog machines, RecipeCatalog recipes)
{
    public Plan Plan(Chain chain)
    {
        ArgumentNullException.ThrowIfNull(chain);

        if (chain.Stages.Count == 0)
        {
            throw new ArgumentException("A chain needs at least one stage.", nameof(chain));
        }

        if (chain.Stages.Count > 1)
        {
            throw new NotSupportedException("Chains with more than one stage arrive in milestone 2.");
        }

        var stage = PlanStage(chain.Stages[0], chain.Goal, out var output);
        return new Plan([stage], output, stage.Stress, LimitingStage: 0);
    }

    private StagePlan PlanStage(Stage stage, Goal goal, out ItemRate output)
    {
        var machine = machines.Find(stage.MachineId)
            ?? throw new ArgumentException($"There's no machine called '{stage.MachineId}'.", nameof(stage));
        var recipe = recipes.FindRecipe(stage.RecipeId)
            ?? throw new ArgumentException($"There's no recipe called '{stage.RecipeId}'.", nameof(stage));
        if (recipe.Machine != machine.Id)
        {
            throw new ArgumentException(
                $"The recipe '{recipe.Id}' is for {recipe.Machine}, not {machine.Id}.", nameof(stage));
        }

        if (stage.FixedRpm is < 0 or > RpmSearch.MaxRpm)
        {
            throw new ArgumentOutOfRangeException(nameof(stage), stage.FixedRpm, $"RPM must be from 0 to {RpmSearch.MaxRpm}.");
        }

        if (stage.FixedCount is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(stage), stage.FixedCount, "A stage needs at least one machine.");
        }

        var settings = (stage.Settings ?? SettingValues.Empty).Resolve(machine.Settings);
        var outputsPerOperation = PerItem(recipe.Outputs.Select(o => (o.Item, o.ExpectedCount)));
        var inputsPerOperation = PerItem(recipe.Inputs.Select(i => (i.Item, (double)i.Count)));

        // One machine's speed. Below its minimum RPM a machine does nothing.
        double PerMachine(int rpm) =>
            rpm < machine.MinimumRpm ? 0 : machine.OperationsPerSecond(rpm, recipe, settings);

        var warnings = new List<PlanWarning>();
        ItemId outputItem;
        int rpm;
        int count;

        switch (goal)
        {
            case TargetRate target:
                if (!double.IsFinite(target.PerSecond) || target.PerSecond < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(goal), target.PerSecond, "A target rate must be 0 or more.");
                }

                var perOperation = outputsPerOperation.FirstOrDefault(o => o.Item == target.Item);
                if (perOperation.Item != target.Item)
                {
                    throw new ArgumentException($"The recipe '{recipe.Id}' doesn't make {target.Item}.", nameof(goal));
                }

                outputItem = target.Item;
                var needed = target.PerSecond / perOperation.Count;
                (rpm, count) = machine.SpeedEffect == SpeedEffect.FixedRate
                    ? SizeFixedRate(machine, stage, needed, PerMachine, warnings)
                    : SizeScaling(machine, stage, needed, PerMachine, warnings);
                break;

            case FixedSpeeds:
                if (machine.SpeedEffect == SpeedEffect.ScalesWithRpm && stage.FixedRpm is null)
                {
                    throw new ArgumentException(
                        $"Working out fixed speeds needs an RPM for {machine.Name}.", nameof(stage));
                }

                outputItem = outputsPerOperation[0].Item;
                rpm = stage.FixedRpm ?? machine.MinimumRpm;
                count = stage.FixedCount ?? 1;
                break;

            default:
                throw new NotSupportedException($"Unknown goal: {goal?.GetType().Name ?? "null"}.");
        }

        if (rpm < machine.MinimumRpm)
        {
            warnings.Add(new PlanWarning(PlanWarnings.BelowMinimumRpm,
                $"{machine.Name} needs at least {machine.MinimumRpm} RPM to work."));
        }

        var operations = count * PerMachine(rpm);
        var outputs = outputsPerOperation.Select(o => new ItemRate(o.Item, operations * o.Count)).ToList();

        output = outputs.First(o => o.Item == outputItem);
        return new StagePlan(
            rpm,
            count,
            operations,
            // Nothing feeds a single stage, so it's assumed to be supplied as fast as it works.
            Busy: operations > 0 ? 1.0 : 0.0,
            Stress: machine.StressImpact * rpm * count,
            [.. inputsPerOperation.Select(i => new ItemRate(i.Item, operations * i.Count))],
            outputs,
            warnings);
    }

    /// <summary>A machine that scales with RPM: pick the machine count, then the lowest RPM (D3, D8).</summary>
    private static (int Rpm, int Count) SizeScaling(
        IMachine machine, Stage stage, double needed, Func<int, double> perMachine, List<PlanWarning> warnings)
    {
        if (stage.FixedRpm is { } fixedRpm)
        {
            var count = stage.FixedCount ?? CountFor(needed, perMachine(fixedRpm));
            WarnIfShort(machine, count, perMachine(fixedRpm), needed, warnings);
            return (fixedRpm, count);
        }

        var machineCount = stage.FixedCount ?? CountFor(needed, perMachine(RpmSearch.MaxRpm));
        double Rate(int rpm) => machineCount * perMachine(rpm);

        var rpmFound = stage.Rounding == Rounding.Down
            ? HighestNotAbove(Rate, needed, machine.MinimumRpm)
            : RpmSearch.Lowest(Rate, needed, machine.MinimumRpm);

        var chosen = rpmFound ?? RpmSearch.MaxRpm;
        if (stage.Rounding != Rounding.Down || chosen == RpmSearch.MaxRpm)
        {
            WarnIfShort(machine, machineCount, perMachine(chosen), needed, warnings, perMachine(RpmSearch.MaxRpm));
        }

        return (chosen, machineCount);
    }

    /// <summary>A fixed-rate machine such as the fan: same speed at any RPM, so pick the count (A4).</summary>
    private static (int Rpm, int Count) SizeFixedRate(
        IMachine machine, Stage stage, double needed, Func<int, double> perMachine, List<PlanWarning> warnings)
    {
        var rpm = stage.FixedRpm ?? machine.MinimumRpm;
        var count = stage.FixedCount ?? CountFor(needed, perMachine(rpm));
        WarnIfShort(machine, count, perMachine(rpm), needed, warnings);
        return (rpm, count);
    }

    /// <summary>The fewest machines going at <paramref name="perMachine"/> that keep up, and at least one.</summary>
    private static int CountFor(double needed, double perMachine) =>
        perMachine <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(needed / perMachine - Tolerance.Epsilon));

    private static void WarnIfShort(
        IMachine machine, int count, double perMachine, double needed, List<PlanWarning> warnings, double? bestPerMachine = null)
    {
        // Below the minimum RPM the machine does nothing; that gets its own warning.
        if (perMachine <= 0 || count * perMachine >= needed - Tolerance.Epsilon)
        {
            return;
        }

        var suggested = CountFor(needed, bestPerMachine ?? perMachine);
        warnings.Add(new PlanWarning(PlanWarnings.NeedsMoreMachines,
            $"{count} × {machine.Name} can't keep up. Use {suggested}.", suggested));
    }

    /// <summary>The highest RPM from <paramref name="minRpm"/> to 256 whose rate doesn't pass the target, for rounding down (D3).</summary>
    private static int? HighestNotAbove(Func<int, double> rate, double target, int minRpm)
    {
        int? highest = null;
        for (var rpm = minRpm; rpm <= RpmSearch.MaxRpm; rpm++)
        {
            if (rate(rpm) <= target + Tolerance.Epsilon)
            {
                highest = rpm;
            }
        }

        return highest ?? minRpm;
    }

    /// <summary>Adds up amounts for the same item, keeping the order each item first appears in.</summary>
    private static List<(ItemId Item, double Count)> PerItem(IEnumerable<(ItemId Item, double Count)> amounts)
    {
        var totals = new List<(ItemId Item, double Count)>();
        foreach (var (item, count) in amounts)
        {
            var index = totals.FindIndex(t => t.Item == item);
            if (index >= 0)
            {
                totals[index] = (item, totals[index].Count + count);
            }
            else
            {
                totals.Add((item, count));
            }
        }

        return totals;
    }
}
