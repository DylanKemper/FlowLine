using FlowLine.Core.Planning;

using static FlowLine.Core.Tests.Planning.PlannerTestData;

namespace FlowLine.Core.Tests.Planning;

/// <summary>The output slider: "I want this many items per second".</summary>
[TestClass]
public class PlannerTargetRateTests
{
    private const double Delta = 1e-9;

    private static Stage Scaling(string recipe = Basic, int? fixedRpm = null, int? fixedCount = 1, Rounding rounding = Rounding.Auto) =>
        new("fake-scaling", recipe, FixedRpm: fixedRpm, FixedCount: fixedCount, Rounding: rounding);

    private static Stage FixedRate(int? fixedCount = null) =>
        new("fake-fixed", Fixed, FixedCount: fixedCount);

    // --- Machines that scale with RPM ---

    [TestMethod]
    public void FindsLowestRpm_RoundingUp()
    {
        var stage = PlanOne(Scaling(), new TargetRate(B, 1.005)).Stages[0];

        Assert.AreEqual(101, stage.Rpm);
        Assert.AreEqual(1, stage.MachineCount);
        Assert.AreEqual(1.01, stage.OperationsPerSecond, Delta);
    }

    [TestMethod]
    public void ExactTarget_NeedsNoRoundingUp()
    {
        Assert.AreEqual(100, PlanOne(Scaling(), new TargetRate(B, 1.0)).Stages[0].Rpm);
    }

    [TestMethod]
    public void RoundTrip_EveryRpm_PlansBackToNoHigherRpmThatStillReachesTheRate()
    {
        for (var rpm = 8; rpm <= RpmSearch.MaxRpm; rpm++)
        {
            var rate = rpm / 100.0;

            var plan = PlanOne(Scaling(), new TargetRate(B, rate));

            Assert.IsLessThanOrEqualTo(rpm, plan.Stages[0].Rpm, $"at {rpm} RPM");
            Assert.IsGreaterThanOrEqualTo(rate - Tolerance.Epsilon, plan.Output.PerSecond, $"at {rpm} RPM");
        }
    }

    [TestMethod]
    public void NeverGoesBelowTheMachinesMinimumRpm()
    {
        Assert.AreEqual(8, PlanOne(Scaling(), new TargetRate(B, 0.01)).Stages[0].Rpm);
    }

    [TestMethod]
    public void RoundingDown_FindsHighestRpmThatDoesntPassTheTarget()
    {
        var plan = PlanOne(Scaling(rounding: Rounding.Down), new TargetRate(B, 1.005));

        Assert.AreEqual(100, plan.Stages[0].Rpm);
        Assert.AreEqual(1.0, plan.Output.PerSecond, Delta);
    }

    [TestMethod]
    public void RoundingUp_IsTheSameAsAuto_ForOneStage()
    {
        Assert.AreEqual(101, PlanOne(Scaling(rounding: Rounding.Up), new TargetRate(B, 1.005)).Stages[0].Rpm);
    }

    [TestMethod]
    public void OneMachineTooSlow_RunsAtMaxRpm_AndSuggestsHowManyMachinesToUse()
    {
        var plan = PlanOne(Scaling(fixedCount: 1), new TargetRate(B, 6));
        var stage = plan.Stages[0];

        Assert.AreEqual(RpmSearch.MaxRpm, stage.Rpm);
        Assert.AreEqual(2.56, plan.Output.PerSecond, Delta);
        var warning = stage.Warnings.Single();
        Assert.AreEqual("needs-more-machines", warning.Code);
        Assert.AreEqual(3, warning.SuggestedCount);
    }

    [TestMethod]
    public void NoFixedCount_UsesFewestMachinesThatKeepUp_ThenLowestRpmForThem()
    {
        var stage = PlanOne(Scaling(fixedCount: null), new TargetRate(B, 6)).Stages[0];

        Assert.AreEqual(3, stage.MachineCount);
        Assert.AreEqual(200, stage.Rpm);
        Assert.IsEmpty(stage.Warnings);
    }

    [TestMethod]
    public void FixedRpm_NoFixedCount_UsesFewestMachinesThatKeepUpAtThatRpm()
    {
        var plan = PlanOne(Scaling(fixedRpm: 128, fixedCount: null), new TargetRate(B, 6));

        Assert.AreEqual(128, plan.Stages[0].Rpm);
        Assert.AreEqual(5, plan.Stages[0].MachineCount);
        Assert.AreEqual(6.4, plan.Output.PerSecond, Delta);
    }

    [TestMethod]
    public void HugeTarget_OneMachine_SuggestsTheMostMachinesPossible_NotOne()
    {
        // 1e10/s needs about 3.9 billion machines, more than an int holds.
        var warning = PlanOne(Scaling(fixedCount: 1), new TargetRate(B, 1e10)).Stages[0].Warnings.Single();

        Assert.AreEqual("needs-more-machines", warning.Code);
        Assert.AreEqual(int.MaxValue, warning.SuggestedCount);
    }

    [TestMethod]
    public void FixedRpmAndCount_TooSlow_WarnsWithSuggestedCount()
    {
        var plan = PlanOne(Scaling(fixedRpm: 100, fixedCount: 2), new TargetRate(B, 3));
        var stage = plan.Stages[0];

        Assert.AreEqual(100, stage.Rpm);
        Assert.AreEqual(2, stage.MachineCount);
        Assert.AreEqual(2.0, plan.Output.PerSecond, Delta);
        Assert.AreEqual(3, stage.Warnings.Single().SuggestedCount);
    }

    // --- Recipes ---

    [TestMethod]
    public void ChanceOutputs_UseTheAverage()
    {
        // C is 1 at 25% per operation, so 0.5 C/s needs 2 operations/s: 200 RPM.
        var plan = PlanOne(Scaling(Chance), new TargetRate(C, 0.5));

        Assert.AreEqual(200, plan.Stages[0].Rpm);
        Assert.AreEqual(C, plan.Output.Item);
        Assert.AreEqual(0.5, plan.Output.PerSecond, Delta);
    }

    [TestMethod]
    public void RepeatedOutputs_AreAddedUp_InFirstSeenOrder()
    {
        // 2 operations/s: B is 1 + 0.5 per operation, C is 0.25.
        var outputs = PlanOne(Scaling(Chance), new TargetRate(C, 0.5)).Stages[0].Outputs;

        Assert.HasCount(2, outputs);
        Assert.AreEqual(B, outputs[0].Item);
        Assert.AreEqual(3.0, outputs[0].PerSecond, Delta);
        Assert.AreEqual(C, outputs[1].Item);
        Assert.AreEqual(0.5, outputs[1].PerSecond, Delta);
    }

    [TestMethod]
    public void Inputs_AreOperationsTimesCount()
    {
        // 2 A per operation, 1 operation/s at 100 RPM.
        var input = PlanOne(Scaling(), new TargetRate(B, 1)).Stages[0].Inputs.Single();

        Assert.AreEqual(A, input.Item);
        Assert.AreEqual(2.0, input.PerSecond, Delta);
    }

    // --- Results ---

    [TestMethod]
    public void Stress_IsImpactTimesRpmTimesMachines()
    {
        // 3 machines at 200 RPM, 4 SU per RPM each.
        var plan = PlanOne(Scaling(fixedCount: null), new TargetRate(B, 6));

        Assert.AreEqual(2400, plan.Stages[0].Stress, Delta);
        Assert.AreEqual(2400, plan.TotalStress, Delta);
    }

    [TestMethod]
    public void OneStage_IsAlwaysFullyBusy_AndIsTheLimitingStage()
    {
        // With nothing before it, the stage is fed as fast as it can work.
        var plan = PlanOne(Scaling(), new TargetRate(B, 1.005));

        Assert.AreEqual(1.0, plan.Stages[0].Busy, Delta);
        Assert.AreEqual(0, plan.LimitingStage);
    }

    [TestMethod]
    public void SettingsReachTheMachine()
    {
        // speed 2 and mode double: 4 times as fast, so 1 B/s needs 25 RPM.
        var stage = new Stage("fake-scaling", Basic, Settings(("speed", "2"), ("mode", "double")), FixedCount: 1);

        Assert.AreEqual(25, PlanOne(stage, new TargetRate(B, 1)).Stages[0].Rpm);
    }

    // --- Fixed-rate machines (A4) ---

    [TestMethod]
    public void FixedRate_SizesByCount_AtMinimumRpm()
    {
        // 0.5 per machine, so 1.2/s needs 3.
        var plan = PlanOne(FixedRate(), new TargetRate(B, 1.2));
        var stage = plan.Stages[0];

        Assert.AreEqual(3, stage.MachineCount);
        Assert.AreEqual(32, stage.Rpm);
        Assert.AreEqual(1.5, plan.Output.PerSecond, Delta);
        Assert.AreEqual(3 * 32 * 2, stage.Stress, Delta);
    }

    [TestMethod]
    public void FixedRate_FixedCountTooFew_WarnsWithSuggestedCount()
    {
        var plan = PlanOne(FixedRate(fixedCount: 2), new TargetRate(B, 1.2));

        Assert.AreEqual(1.0, plan.Output.PerSecond, Delta);
        var warning = plan.Stages[0].Warnings.Single();
        Assert.AreEqual("needs-more-machines", warning.Code);
        Assert.AreEqual(3, warning.SuggestedCount);
    }
}
