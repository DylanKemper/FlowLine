using Bunit;

using FlowLine.Web.State;

namespace FlowLine.Web.Tests.Pages;

/// <summary>The calculator page's number fields and unit switch, working together with the real planner.</summary>
[TestClass]
public sealed class CalculatorInputTests : BunitContext
{
    public CalculatorInputTests()
    {
        Services.AddFlowLine();
    }

    [TestMethod]
    [DataRow("minute", "60.00")]
    [DataRow("hour", "3600.00")]
    public void ChangingTheUnit_ConvertsTheRates_ButNotTheRpm(string unit, string expected)
    {
        var page = this.RenderCalculatorInLayout();

        page.Find($"[data-unit={unit}]").Click();

        Assert.AreEqual(expected, page.Find("#target").GetAttribute("value"));
        StringAssert.Contains(page.Find("label[for=target]").TextContent, $"per {unit}");
        StringAssert.Contains(page.Find("#result-rate").TextContent, expected);
        StringAssert.Contains(page.Find("#result-rate").TextContent, $"per {unit}");
        StringAssert.Contains(page.Find("#result-rpm").TextContent, "113");
    }

    [TestMethod]
    public void TheUnitSwitch_ShowsWhichUnitIsOn()
    {
        var page = this.RenderCalculatorInLayout();
        Assert.AreEqual("true", page.Find("[data-unit=second]").GetAttribute("aria-pressed"));

        page.Find("[data-unit=minute]").Click();

        Assert.AreEqual("false", page.Find("[data-unit=second]").GetAttribute("aria-pressed"));
        Assert.AreEqual("true", page.Find("[data-unit=minute]").GetAttribute("aria-pressed"));
    }

    [TestMethod]
    public void TypingARatePerMinute_FindsTheSameRpmAsPerSecond()
    {
        var page = this.RenderCalculatorInLayout();
        page.Find("[data-unit=minute]").Click();

        page.Find("#target").Change("90");

        StringAssert.Contains(page.Find("#result-rpm").TextContent, "183");
    }

    [TestMethod]
    [DataRow("#target", "lots")]
    [DataRow("#rpm", "257")]
    [DataRow("#rpm", "0")]
    [DataRow("#count", "0")]
    [DataRow("#count", "1.5")]
    [DataRow("#count", "99999999999")]
    public void BadText_IsMarked_AndTheResultStaysTheSame(string box, string text)
    {
        var page = this.RenderCalculatorInLayout();

        page.Find(box).Change(text);

        Assert.AreEqual("true", page.Find(box).GetAttribute("aria-invalid"));
        StringAssert.Contains(page.Find("#result-rpm").TextContent, "113");
        StringAssert.Contains(page.Find("#result-rate").TextContent, "1.00");
    }

    [TestMethod]
    public void TheRpmSlider_SetsTheRpm()
    {
        var page = this.RenderCalculatorInLayout();

        page.Find("#rpm-slider").Input("256");

        Assert.AreEqual("256", page.Find("#rpm").GetAttribute("value"));
        StringAssert.Contains(page.Find("#result-rate").TextContent, "1.82");
    }

    [TestMethod]
    public void TheCountButtons_AddAndRemovePresses()
    {
        var page = this.RenderCalculatorInLayout();

        page.Find("#count-more").Click();
        Assert.AreEqual("2", page.Find("#count").GetAttribute("value"));

        page.Find("#count-less").Click();
        Assert.AreEqual("1", page.Find("#count").GetAttribute("value"));
        Assert.IsTrue(page.Find("#count-less").HasAttribute("disabled"));
    }
}
