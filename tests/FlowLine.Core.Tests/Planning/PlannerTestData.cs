using FlowLine.Core.Items;
using FlowLine.Core.Machines;
using FlowLine.Core.Planning;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Planning;

/// <summary>
/// A machine whose speed scales with RPM, with an easy formula:
/// operations per second = rpm / 100 × speed × (2 if mode is "double").
/// At 256 RPM with default settings, one machine does 2.56 operations per second.
/// </summary>
internal sealed class FakeScalingMachine : IMachine
{
    public string Id => "fake-scaling";
    public string Name => "Fake Scaling Machine";
    public SpeedEffect SpeedEffect => SpeedEffect.ScalesWithRpm;
    public int MinimumRpm => 8;
    public double StressImpact => 4;

    public IReadOnlyList<MachineSetting> Settings { get; } =
    [
        new NumberSetting("speed", "Speed", "×", Min: 0.5, Max: 4, Step: 0.5, Default: 1),
        new ChoiceSetting("mode", "Mode", [new("normal", "Normal"), new("double", "Double")], Default: "normal"),
    ];

    public double OperationsPerSecond(int rpm, Recipe recipe, SettingValues settings) =>
        rpm / 100.0 * settings.Number("speed") * (settings.Choice("mode") == "double" ? 2 : 1);
}

/// <summary>
/// A machine whose speed doesn't depend on RPM, like the Encased Fan:
/// 0.5 operations per second per machine at any RPM from 32 up.
/// </summary>
internal sealed class FakeFixedRateMachine : IMachine
{
    public string Id => "fake-fixed";
    public string Name => "Fake Fixed-Rate Machine";
    public SpeedEffect SpeedEffect => SpeedEffect.FixedRate;
    public int MinimumRpm => 32;
    public double StressImpact => 2;
    public IReadOnlyList<MachineSetting> Settings { get; } = [];

    public double OperationsPerSecond(int rpm, Recipe recipe, SettingValues settings) => 0.5;
}

internal static class PlannerTestData
{
    public static readonly ItemId A = new("test:a");
    public static readonly ItemId B = new("test:b");
    public static readonly ItemId C = new("test:c");

    /// <summary>2 A → 1 B.</summary>
    public const string Basic = "test:scaling/basic";

    /// <summary>1 A → 1 B, 1 C at 25%, 1 B at 50%. Expected per operation: 1.5 B, 0.25 C.</summary>
    public const string Chance = "test:scaling/chance";

    /// <summary>1 A → 1 B, on the fixed-rate machine.</summary>
    public const string Fixed = "test:fixed/basic";

    private const string RecipesJson = """
        {
          "createVersion": "test",
          "items": [
            { "id": "test:a", "name": "A" },
            { "id": "test:b", "name": "B" },
            { "id": "test:c", "name": "C" }
          ],
          "recipes": [
            {
              "id": "test:scaling/basic",
              "machine": "fake-scaling",
              "inputs": [ { "item": "test:a", "count": 2 } ],
              "outputs": [ { "item": "test:b", "count": 1 } ]
            },
            {
              "id": "test:scaling/chance",
              "machine": "fake-scaling",
              "inputs": [ { "item": "test:a", "count": 1 } ],
              "outputs": [
                { "item": "test:b", "count": 1 },
                { "item": "test:c", "count": 1, "chance": 0.25 },
                { "item": "test:b", "count": 1, "chance": 0.5 }
              ]
            },
            {
              "id": "test:fixed/basic",
              "machine": "fake-fixed",
              "inputs": [ { "item": "test:a", "count": 1 } ],
              "outputs": [ { "item": "test:b", "count": 1 } ]
            }
          ]
        }
        """;

    public static readonly Planner TestPlanner = new(
        new MachineCatalog([new FakeScalingMachine(), new FakeFixedRateMachine()]),
        RecipeCatalog.FromJson(RecipesJson));

    /// <summary>Plans a one-stage chain.</summary>
    public static Plan PlanOne(Stage stage, Goal goal) => TestPlanner.Plan(new Chain([stage], goal));

    public static SettingValues Settings(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(v => v.Key, v => v.Value));
}
