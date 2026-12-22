using FlowLine.Core.Items;
using FlowLine.Core.Machines;

namespace FlowLine.Core.Planning;

/// <summary>
/// One machine type running one recipe. The calculator is a chain with one stage (decision A1).
/// </summary>
/// <param name="Settings">The machine's settings; null means all defaults.</param>
/// <param name="FixedRpm">Set when the player chose the RPM (the RPM slider, or a speed set in Advanced).</param>
/// <param name="FixedCount">Set when the player chose the number of machines. The calculator uses 1.</param>
/// <param name="Rounding">Whether to round the RPM up or down to a whole number (decision D3).</param>
public sealed record Stage(
    string MachineId,
    string RecipeId,
    SettingValues? Settings = null,
    int? FixedRpm = null,
    int? FixedCount = null,
    Rounding Rounding = Rounding.Auto);

/// <summary>Decision D3. Auto rounds up, so every machine keeps up with what feeds it.</summary>
public enum Rounding
{
    Auto,
    Up,
    Down,
}

/// <summary>What the player is asking for.</summary>
public abstract record Goal;

/// <summary>"I want this many of this item per second": the planner finds RPMs and machine counts.</summary>
public sealed record TargetRate(ItemId Item, double PerSecond) : Goal;

/// <summary>"Here are my speeds, what do I get?": the planner only works out the results.</summary>
public sealed record FixedSpeeds : Goal;

public sealed record Chain(IReadOnlyList<Stage> Stages, Goal Goal);
