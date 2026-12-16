using FlowLine.Core.Planning;

namespace FlowLine.Core.Tests.Planning;

[TestClass]
public class RpmSearchTests
{
    // Made-up rates, so these tests don't depend on any real machine's formula.
    private static double Linear(int rpm) => rpm / 10.0;            // 0.1 per RPM, 25.6 at 256
    private static double Stepped(int rpm) => Math.Floor(rpm / 10.0); // jumps by 1 every 10 RPM

    [TestMethod]
    [DataRow(2.0, 20)]
    [DataRow(0.15, 2)]
    [DataRow(12.8, 128)]
    public void Lowest_FindsLowestRpmThatMeetsTarget(double target, int expected)
    {
        Assert.AreEqual(expected, RpmSearch.Lowest(Linear, target));
    }

    [TestMethod]
    public void Lowest_ReturnsMaxRpm_WhenOnlyMaxRpmReachesTarget()
    {
        Assert.AreEqual(RpmSearch.MaxRpm, RpmSearch.Lowest(Linear, 25.6));
    }

    [TestMethod]
    public void Lowest_ReturnsNull_WhenMaxRpmFallsShort()
    {
        Assert.IsNull(RpmSearch.Lowest(Linear, 30));
    }

    [TestMethod]
    public void Lowest_ReturnsMinRpm_WhenTargetIsZero()
    {
        Assert.AreEqual(0, RpmSearch.Lowest(Linear, 0));
    }

    [TestMethod]
    public void Lowest_NeverReturnsBelowMinRpm()
    {
        Assert.AreEqual(50, RpmSearch.Lowest(Linear, 1.0, minRpm: 50));
    }

    [TestMethod]
    public void Lowest_IgnoresFloatingPointNoiseWithinTolerance()
    {
        // 2.0 plus noise far smaller than Tolerance.Epsilon still counts as met at 20 RPM.
        Assert.AreEqual(20, RpmSearch.Lowest(Linear, 2.0 + 1e-12));
    }

    [TestMethod]
    public void Lowest_DoesNotTreatRealShortfallAsMet()
    {
        // 2.0 plus more than Tolerance.Epsilon is a real shortfall at 20 RPM, so 21 is needed.
        Assert.AreEqual(21, RpmSearch.Lowest(Linear, 2.0 + 1e-6));
    }

    [TestMethod]
    [DataRow(3.0, 30)]
    [DataRow(2.5, 30)]
    [DataRow(1.0, 10)]
    public void Lowest_FindsFirstRpmAfterAStep(double target, int expected)
    {
        Assert.AreEqual(expected, RpmSearch.Lowest(Stepped, target));
    }

    [TestMethod]
    public void MaxRpm_Is256()
    {
        Assert.AreEqual(256, RpmSearch.MaxRpm);
    }

    [TestMethod]
    public void Epsilon_Is1e9()
    {
        Assert.AreEqual(1e-9, Tolerance.Epsilon);
    }
}
