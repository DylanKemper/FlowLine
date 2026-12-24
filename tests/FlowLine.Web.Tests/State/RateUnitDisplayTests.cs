using FlowLine.Web.State;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class RateUnitDisplayTests
{
    [TestMethod]
    [DataRow(RateUnit.Second, "1.82", "/s")]
    [DataRow(RateUnit.Minute, "109.09", "/min")]
    [DataRow(RateUnit.Hour, "6545.45", "/h")]
    public void ShowsAPerSecondRateInTheUnit(RateUnit unit, string shown, string suffix)
    {
        Assert.AreEqual(shown, unit.Show(20.0 / 11));
        Assert.AreEqual(suffix, unit.Suffix());
    }
}
