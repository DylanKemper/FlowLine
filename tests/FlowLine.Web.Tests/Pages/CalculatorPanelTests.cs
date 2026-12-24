using Bunit;

using FlowLine.Web.Components;
using FlowLine.Web.State;

namespace FlowLine.Web.Tests.Pages;

/// <summary>The calculator page is made of the panels, and they all follow the same state.</summary>
[TestClass]
public sealed class CalculatorPanelTests : BunitContext
{
    public CalculatorPanelTests()
    {
        Services.AddFlowLine();
    }

    [TestMethod]
    public void ThePage_UsesEveryPanel()
    {
        var page = this.RenderCalculatorInLayout();

        Assert.HasCount(1, page.FindComponents<RecipePicker>());
        Assert.HasCount(1, page.FindComponents<MachinePanel>());
        Assert.HasCount(1, page.FindComponents<WarningPanel>());
        Assert.HasCount(1, page.FindComponents<ResultPanel>());
    }

    [TestMethod]
    public void PickingARecipe_UpdatesEveryPanel()
    {
        var page = this.RenderCalculatorInLayout();

        page.Find("[data-recipe='create:pressing/sugar_cane']").Click();

        Assert.AreEqual("true", page.Find("[data-recipe='create:pressing/sugar_cane']").GetAttribute("aria-pressed"));
        StringAssert.Contains(page.Find("[data-slot=input]").TextContent, "Sugar Cane");
        StringAssert.Contains(page.Find("[data-slot=output]").TextContent, "Paper");
        StringAssert.Contains(page.Find("label[for=target]").TextContent, "Paper");
        StringAssert.Contains(page.Find("#result-rate").TextContent, "Paper");
    }

    [TestMethod]
    public void ChangingTheUnit_UpdatesTheMachinePanel()
    {
        var page = this.RenderCalculatorInLayout();

        page.Find("[data-unit=hour]").Click();

        StringAssert.Contains(page.Find("[data-slot=output]").TextContent, "3600.00/h");
    }
}
