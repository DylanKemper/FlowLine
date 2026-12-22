using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Machines;

[TestClass]
public class MechanicalPressTests
{
    private static readonly MechanicalPress Press = new();
    private static readonly RecipeCatalog Recipes = new();
    private static readonly Recipe IronSheet = Recipes.FindRecipe("create:pressing/iron_ingot")!;
    private static readonly Recipe Paper = Recipes.FindRecipe("create:pressing/sugar_cane")!;

    private static double Rate(int rpm, Recipe? recipe = null) =>
        Press.OperationsPerSecond(rpm, recipe ?? IronSheet, SettingValues.Empty);

    // --- What the press declares ---

    [TestMethod]
    public void Metadata_MatchesTheGame()
    {
        Assert.AreEqual("mechanical-press", Press.Id);
        Assert.AreEqual("Mechanical Press", Press.Name);
        Assert.AreEqual(SpeedEffect.ScalesWithRpm, Press.SpeedEffect);
        Assert.AreEqual(1, Press.MinimumRpm);
        Assert.AreEqual(8, Press.StressImpact, "Measured with goggles: 8 SU per RPM.");
        Assert.IsEmpty(Press.Settings, "Milestone 1 models the press over a depot; belt feeding comes later.");
    }

    // --- Values timed in the game ---

    /// <summary>
    /// Iron sheets pressed in 60 seconds on a depot, timed in Create 6.0.10 (Minecraft 1.21.1),
    /// measured 2026-12-16. Counts are whole presses, so the formula must be within one of each.
    /// </summary>
    [TestMethod]
    [DataRow(256, 109)]
    [DataRow(225, 100)]
    [DataRow(128, 63)]
    [DataRow(64, 37)]
    [DataRow(32, 19)]
    public void PressesPerMinute_MatchInGameTimings(int rpm, int measured)
    {
        Assert.AreEqual(measured, Rate(rpm) * 60, 1.0, $"at {rpm} RPM");
    }

    // --- The formula, tick by tick ---

    /// <summary>
    /// Head speed s = whole part of (1 + 59 × RPM ÷ 512); ticks per press = ⌊240 ÷ s⌋ + 3;
    /// presses per second = 20 ÷ ticks.
    /// </summary>
    [TestMethod]
    [DataRow(1, 243)]     // s = 1
    [DataRow(8, 243)]     // s = 1
    [DataRow(32, 63)]     // s = 4
    [DataRow(64, 33)]     // s = 8
    [DataRow(112, 21)]    // s = 13
    [DataRow(113, 20)]    // s = 14: exactly 1 press per second
    [DataRow(121, 20)]    // s = 14: the same step as 113
    [DataRow(122, 19)]    // s = 15
    [DataRow(128, 19)]    // s = 15
    [DataRow(225, 12)]    // s = 26
    [DataRow(226, 11)]    // s = 27: already as fast as 256
    [DataRow(256, 11)]    // s = 30
    public void Rate_Is20TicksPerSecondOverTicksPerPress(int rpm, int ticksPerPress)
    {
        Assert.AreEqual(20.0 / ticksPerPress, Rate(rpm), 1e-12, $"at {rpm} RPM");
    }

    [TestMethod]
    public void Rate_NeverDrops_AsRpmRises()
    {
        // RpmSearch relies on this to find the lowest RPM that reaches a target.
        var previous = 0.0;
        for (var rpm = Press.MinimumRpm; rpm <= RpmSearch.MaxRpm; rpm++)
        {
            var rate = Rate(rpm);
            Assert.IsGreaterThanOrEqualTo(previous, rate, $"at {rpm} RPM");
            previous = rate;
        }
    }

    [TestMethod]
    public void Rate_IsTheSameForEveryPressingRecipe()
    {
        Assert.AreEqual(Rate(128, IronSheet), Rate(128, Paper));
    }
}
