using FlowLine.Core.Items;

namespace FlowLine.Core.Planning;

public sealed record ItemRate(ItemId Item, double PerSecond);

/// <summary>The answer for one stage.</summary>
/// <param name="Rpm">The RPM to set.</param>
/// <param name="MachineCount">How many machines to build.</param>
/// <param name="OperationsPerSecond">What all the stage's machines actually do, after rounding.</param>
/// <param name="Busy">From 0 to 1: how much of the time the machines are working (decision D4).</param>
/// <param name="Stress">SU for all the stage's machines.</param>
/// <param name="Inputs">What the stage takes in, per item.</param>
/// <param name="Outputs">What the stage makes, per item. Chance outputs are averages.</param>
public sealed record StagePlan(
    int Rpm,
    int MachineCount,
    double OperationsPerSecond,
    double Busy,
    double Stress,
    IReadOnlyList<ItemRate> Inputs,
    IReadOnlyList<ItemRate> Outputs,
    IReadOnlyList<PlanWarning> Warnings);

/// <summary>The planner's answer for a whole chain.</summary>
/// <param name="Output">The goal item's actual rate, or the last stage's first output for fixed speeds.</param>
/// <param name="LimitingStage">The index of the stage that holds the line back first.</param>
public sealed record Plan(
    IReadOnlyList<StagePlan> Stages,
    ItemRate Output,
    double TotalStress,
    int LimitingStage);

/// <summary>
/// Something the player should know about a valid request that can't be fully met.
/// <see cref="Code"/> is fixed so the UI can rely on it: see <see cref="PlanWarnings"/>.
/// </summary>
public sealed record PlanWarning(string Code, string Message, int? SuggestedCount = null);

public static class PlanWarnings
{
    /// <summary>The machines can't keep up even at their top speed. SuggestedCount says how many would.</summary>
    public const string NeedsMoreMachines = "needs-more-machines";

    /// <summary>The RPM is below the machine's minimum, so it does nothing.</summary>
    public const string BelowMinimumRpm = "below-minimum-rpm";
}
