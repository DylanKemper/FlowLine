using FlowLine.Core.Recipes;

namespace FlowLine.Core.Machines;

/// <summary>Whether RPM changes how fast a machine works (decision A4).</summary>
public enum SpeedEffect
{
    /// <summary>Faster at higher RPM. The planner finds the RPM.</summary>
    ScalesWithRpm,

    /// <summary>The same speed at any RPM from the minimum up, like the Encased Fan. The planner finds the machine count.</summary>
    FixedRate,
}

/// <summary>
/// One kind of machine and its formula (decision A2). Machines only answer
/// "how fast does one of me go at this RPM?"; the planner answers everything else.
/// </summary>
public interface IMachine
{
    /// <summary>Used in recipes.json and share links, such as "mechanical-press".</summary>
    string Id { get; }

    /// <summary>Shown to the player, such as "Mechanical Press".</summary>
    string Name { get; }

    SpeedEffect SpeedEffect { get; }

    /// <summary>The lowest RPM at which the machine works at all.</summary>
    int MinimumRpm { get; }

    /// <summary>Stress (SU) per RPM for one machine.</summary>
    double StressImpact { get; }

    /// <summary>Extra settings the UI builds controls for (decision A3).</summary>
    IReadOnlyList<MachineSetting> Settings { get; }

    /// <summary>
    /// Operations per second for one machine. Forwards only: the planner works out RPM
    /// from a target with <see cref="Planning.RpmSearch"/>. Only called with an RPM from
    /// <see cref="MinimumRpm"/> to 256 and with settings already checked and filled in.
    /// </summary>
    double OperationsPerSecond(int rpm, Recipe recipe, SettingValues settings);
}
