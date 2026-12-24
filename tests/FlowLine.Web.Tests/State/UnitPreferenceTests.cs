using FlowLine.Web.State;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class UnitPreferenceTests
{
    [TestMethod]
    [DataRow(RateUnit.Second, 1.0, "second")]
    [DataRow(RateUnit.Minute, 60.0, "minute")]
    [DataRow(RateUnit.Hour, 3600.0, "hour")]
    public void EachUnit_HasItsLengthAndName(RateUnit unit, double seconds, string word)
    {
        Assert.AreEqual(seconds, unit.Seconds());
        Assert.AreEqual(word, unit.Word());
    }

    [TestMethod]
    [DataRow(RateUnit.Second, 0.1, 0.01)]
    [DataRow(RateUnit.Minute, 5.0, 0.5)]
    [DataRow(RateUnit.Hour, 100.0, 30.0)]
    public void EachUnit_HasStepsThatSuitItsSize(RateUnit unit, double buttonStep, double sliderStep)
    {
        Assert.AreEqual(buttonStep, unit.ButtonStep());
        Assert.AreEqual(sliderStep, unit.SliderStep());
    }

    [TestMethod]
    public void StartsPerSecond()
    {
        Assert.AreEqual(RateUnit.Second, new UnitPreference().Unit);
    }

    [TestMethod]
    public void Set_ChangesTheUnit_AndRaisesChanged()
    {
        var preference = new UnitPreference();
        var raised = 0;
        preference.Changed += () => raised++;

        preference.Set(RateUnit.Hour);

        Assert.AreEqual(RateUnit.Hour, preference.Unit);
        Assert.AreEqual(1, raised);
    }

    [TestMethod]
    public void AddFlowLine_SharesOnePreferenceAcrossThePage()
    {
        using var provider = new ServiceCollection().AddFlowLine().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var preference = scope.ServiceProvider.GetService<UnitPreference>();

        Assert.IsNotNull(preference);
        Assert.AreSame(preference, scope.ServiceProvider.GetService<UnitPreference>());
    }
}
