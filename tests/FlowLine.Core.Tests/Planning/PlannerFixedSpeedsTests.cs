using FlowLine.Core.Machines;
using FlowLine.Core.Planning;

using static FlowLine.Core.Tests.Planning.PlannerTestData;

namespace FlowLine.Core.Tests.Planning;

/// <summary>The RPM slider: "what do I get at this speed?".</summary>
[TestClass]
public class PlannerFixedSpeedsTests
{
    private const double Delta = 1e-9;

    [TestMethod]
    public void EvaluatesTheGivenRpmAndCount()
    {
        // 2 machines at 150 RPM: 3 operations/s, each 2 A → 1 B.
        var plan = PlanOne(new Stage("fake-scaling", Basic, FixedRpm: 150, FixedCount: 2), new FixedSpeeds());
        var stage = plan.Stages[0];

        Assert.AreEqual(150, stage.Rpm);
        Assert.AreEqual(2, stage.MachineCount);
        Assert.AreEqual(3.0, stage.OperationsPerSecond, Delta);
        Assert.AreEqual(6.0, stage.Inputs.Single().PerSecond, Delta);
        Assert.AreEqual(3.0, stage.Outputs.Single().PerSecond, Delta);
        Assert.AreEqual(2 * 150 * 4, stage.Stress, Delta);
        Assert.IsEmpty(stage.Warnings);
    }

    [TestMethod]
    public void NoFixedCount_MeansOneMachine()
    {
        var stage = PlanOne(new Stage("fake-scaling", Basic, FixedRpm: 100), new FixedSpeeds()).Stages[0];

        Assert.AreEqual(1, stage.MachineCount);
        Assert.AreEqual(1.0, stage.OperationsPerSecond, Delta);
    }

    [TestMethod]
    public void Output_IsTheRecipesFirstOutput()
    {
        var plan = PlanOne(new Stage("fake-scaling", Chance, FixedRpm: 100), new FixedSpeeds());

        Assert.AreEqual(B, plan.Output.Item);
        Assert.AreEqual(1.5, plan.Output.PerSecond, Delta);
    }

    [TestMethod]
    public void BelowMinimumRpm_ProducesNothing_AndWarns()
    {
        var plan = PlanOne(new Stage("fake-scaling", Basic, FixedRpm: 4), new FixedSpeeds());

        Assert.AreEqual(0, plan.Output.PerSecond);
        Assert.AreEqual("below-minimum-rpm", plan.Stages[0].Warnings.Single().Code);
    }

    [TestMethod]
    public void SettingDefaults_AreFilledIn()
    {
        // speed defaults to 1 and mode to normal: 1 operation/s at 100 RPM.
        var stage = PlanOne(new Stage("fake-scaling", Basic, SettingValues.Empty, FixedRpm: 100), new FixedSpeeds()).Stages[0];

        Assert.AreEqual(1.0, stage.OperationsPerSecond, Delta);
    }

    // --- Fixed-rate machines (A4) ---

    [TestMethod]
    [DataRow(32)]
    [DataRow(64)]
    [DataRow(256)]
    public void FixedRate_SameSpeedAtAnyRpmFromTheMinimum(int rpm)
    {
        var plan = PlanOne(new Stage("fake-fixed", Fixed, FixedRpm: rpm, FixedCount: 4), new FixedSpeeds());

        Assert.AreEqual(2.0, plan.Output.PerSecond, Delta);
    }

    [TestMethod]
    public void FixedRate_NoFixedRpm_RunsAtTheMinimum()
    {
        var stage = PlanOne(new Stage("fake-fixed", Fixed, FixedCount: 4), new FixedSpeeds()).Stages[0];

        Assert.AreEqual(32, stage.Rpm);
        Assert.AreEqual(2.0, stage.OperationsPerSecond, Delta);
    }

    [TestMethod]
    public void FixedRate_BelowMinimumRpm_ProducesNothing_AndWarns()
    {
        var plan = PlanOne(new Stage("fake-fixed", Fixed, FixedRpm: 16, FixedCount: 4), new FixedSpeeds());

        Assert.AreEqual(0, plan.Output.PerSecond);
        Assert.AreEqual("below-minimum-rpm", plan.Stages[0].Warnings.Single().Code);
    }
}
