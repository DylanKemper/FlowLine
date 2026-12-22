using Bunit;

using FlowLine.Web.Pages;
using FlowLine.Web.State;

namespace FlowLine.Web.Tests.Pages;

/// <summary>
/// Checks the rough, unstyled calculator page from step 6a. Step 6b restyles it but keeps these
/// element IDs, so these tests should keep passing.
/// </summary>
[TestClass]
public sealed class CalculatorPageTests : BunitContext
{
    public CalculatorPageTests()
    {
        Services.AddFlowLine();
    }

    [TestMethod]
    public void ShowsTheStartingSetup()
    {
        var page = Render<Calculator>();

        StringAssert.Contains(page.Find("#result-rpm").TextContent, "113");
        StringAssert.Contains(page.Find("#result-rate").TextContent, "1.00");
        StringAssert.Contains(page.Find("#result-stress").TextContent, "904");
        Assert.IsEmpty(page.FindAll("#warning"));
    }

    [TestMethod]
    public void ListsEveryPressRecipe()
    {
        var page = Render<Calculator>();

        Assert.HasCount(8, page.FindAll("[data-recipe]"));
    }

    [TestMethod]
    public void TypingATarget_UpdatesTheRpm()
    {
        var page = Render<Calculator>();

        page.Find("#target").Change("1.5");

        StringAssert.Contains(page.Find("#result-rpm").TextContent, "183");
    }

    [TestMethod]
    public void TypingAnRpm_UpdatesTheRate()
    {
        var page = Render<Calculator>();

        page.Find("#rpm").Change("256");

        StringAssert.Contains(page.Find("#result-rate").TextContent, "1.82");
        StringAssert.Contains(page.Find("#result-stress").TextContent, "2048");
    }

    [TestMethod]
    public void TooHighATarget_ShowsTheWarning_AndItsButtonFixesIt()
    {
        var page = Render<Calculator>();

        page.Find("#target").Change("2");

        Assert.HasCount(1, page.FindAll("#warning"));
        StringAssert.Contains(page.Find("#use-suggested").TextContent, "2");

        page.Find("#use-suggested").Click();

        Assert.AreEqual("2", page.Find("#count").GetAttribute("value"));
        StringAssert.Contains(page.Find("#result-rpm").TextContent, "113");
        Assert.IsEmpty(page.FindAll("#warning"));
    }
}
