using FlowLine.Core.Recipes;

namespace FlowLine.Core.Machines;

/// <summary>
/// The Mechanical Press, pressing items on a depot. Formula worked out from Create 6.0.10's
/// source and confirmed by timing it in the game (see MechanicalPressTests).
/// </summary>
public sealed class MechanicalPress : IMachine
{
    public string Id => "mechanical-press";
    public string Name => "Mechanical Press";
    public SpeedEffect SpeedEffect => SpeedEffect.ScalesWithRpm;
    public int MinimumRpm => 1;
    public double StressImpact => 8;
    public IReadOnlyList<MachineSetting> Settings { get; } = [];

    /// <summary>
    /// Head speed s = whole part of (1 + 59 × RPM ÷ 512), capped at 512 RPM.
    /// One press takes ⌊240 ÷ s⌋ + 3 ticks, and the game runs 20 ticks a second.
    /// Every pressing recipe takes the same time, so the recipe isn't used.
    /// </summary>
    public double OperationsPerSecond(int rpm, Recipe recipe, SettingValues settings)
    {
        var headSpeed = (int)(1 + 59 * Math.Min(rpm / 512.0, 1));
        var ticksPerPress = 240 / headSpeed + 3;
        return 20.0 / ticksPerPress;
    }
}
