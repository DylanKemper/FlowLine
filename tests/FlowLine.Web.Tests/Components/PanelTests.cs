using Bunit;

using FlowLine.Core.Items;
using FlowLine.Web.Components;
using FlowLine.Web.State;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.Tests.Components;

/// <summary>Each panel on its own, drawn from a real <see cref="CalculatorState"/>.</summary>
[TestClass]
public sealed class PanelTests : BunitContext
{
    private const string IronSheetRecipe = "create:pressing/iron_ingot";

    private readonly CalculatorState state;

    public PanelTests()
    {
        Services.AddFlowLine();
        state = Services.GetRequiredService<CalculatorState>();
        state.SelectRecipe(IronSheetRecipe);
    }

    // ---- Item square ----

    [TestMethod]
    public void ItemSquare_ShowsInitials_AndIsHiddenFromScreenReaders()
    {
        var square = Render<ItemSquare>(p => p.Add(s => s.Item, new ItemId("minecraft:iron_ingot"))).Find(".item-square");

        Assert.AreEqual("II", square.TextContent.Trim());
        Assert.AreEqual("true", square.GetAttribute("aria-hidden"));
        StringAssert.Contains(square.GetAttribute("style"), "background");
    }

    // ---- Recipe picker ----

    [TestMethod]
    public void RecipePicker_NamesTheOutputAndInput_WithASquareForEach()
    {
        var button = Render<RecipePicker>(p => p.Add(c => c.State, state)).Find($"[data-recipe='{IronSheetRecipe}']");

        StringAssert.Contains(button.TextContent, "Iron Sheet");
        StringAssert.Contains(button.TextContent, "from Iron Ingot");
        Assert.HasCount(2, button.QuerySelectorAll(".item-square"));
    }

    [TestMethod]
    public void RecipePicker_MarksOnlyTheChosenRecipe()
    {
        var picker = Render<RecipePicker>(p => p.Add(c => c.State, state));

        var pressed = picker.FindAll("[data-recipe][aria-pressed=true]");

        Assert.HasCount(1, pressed);
        Assert.AreEqual(IronSheetRecipe, pressed[0].GetAttribute("data-recipe"));
    }

    [TestMethod]
    public void RecipePicker_ClickingARecipe_SelectsIt()
    {
        var picker = Render<RecipePicker>(p => p.Add(c => c.State, state));

        picker.Find("[data-recipe='create:pressing/sugar_cane']").Click();

        Assert.AreEqual("create:pressing/sugar_cane", state.Recipe.Id);
    }

    // ---- Machine panel ----

    [TestMethod]
    [DataRow(RateUnit.Second, "1.00/s")]
    [DataRow(RateUnit.Minute, "60.00/min")]
    public void MachinePanel_ShowsWhatGoesInAndOut(RateUnit unit, string rate)
    {
        var panel = Render<MachinePanel>(p => p.Add(c => c.State, state).Add(c => c.Unit, unit));

        var input = panel.Find("[data-slot=input]").TextContent;
        var output = panel.Find("[data-slot=output]").TextContent;

        StringAssert.Contains(input, "Iron Ingot");
        StringAssert.Contains(input, rate);
        StringAssert.Contains(output, "Iron Sheet");
        StringAssert.Contains(output, rate);
    }

    [TestMethod]
    [DataRow(1, "113 RPM")]
    [DataRow(2, "2 × 113 RPM")]
    public void MachinePanel_ShowsTheSpeed_AndTheCountWhenThereIsMoreThanOne(int count, string expected)
    {
        state.SetRpm(113);
        state.SetCount(count);

        var panel = Render<MachinePanel>(p => p.Add(c => c.State, state).Add(c => c.Unit, RateUnit.Second));

        Assert.AreEqual(expected, panel.Find("#machine-speed").TextContent.Trim());
    }

    // ---- Warning panel ----

    [TestMethod]
    public void WarningPanel_KeepsAnEmptyLiveRegion_WhenThereIsNoWarning()
    {
        // Screen readers only announce text added to a region that was already on the page.
        var panel = Render<WarningPanel>(p => p.Add(c => c.State, state));

        Assert.AreEqual("", panel.Find("[role=status]").TextContent.Trim());
        Assert.IsEmpty(panel.FindAll("#warning"));
    }

    [TestMethod]
    public void WarningPanel_ShowsTheWarning_AndItsButtonUsesTheSuggestedCount()
    {
        state.SetTarget(2);
        var panel = Render<WarningPanel>(p => p.Add(c => c.State, state));

        StringAssert.Contains(panel.Find("[role=status] #warning").TextContent, state.Warning!.Message);
        panel.Find("#use-suggested").Click();

        Assert.AreEqual(2, state.MachineCount);
        Assert.IsNull(state.Warning);
    }

    // ---- Result panel ----

    [TestMethod]
    public void ResultPanel_ShowsSpeedRateAndStress_InTheChosenUnit()
    {
        var panel = Result(RateUnit.Minute);

        StringAssert.Contains(panel.Find("#result-rpm").TextContent, "113 RPM");
        StringAssert.Contains(panel.Find("#result-rate").TextContent, "60.00");
        StringAssert.Contains(panel.Find("#result-rate").TextContent, "Iron Sheet per minute");
        StringAssert.Contains(panel.Find("#result-stress").TextContent, "904 SU");
    }

    [TestMethod]
    public void ResultPanel_ExplainsWhyThisRpm()
    {
        var note = Result().Find("#result-note").TextContent;

        StringAssert.Contains(note, "113 RPM is the lowest speed that reaches 1.00/s.");
        StringAssert.Contains(note, "Anything up to 121 RPM gives the same rate");
    }

    [TestMethod]
    public void ResultPanel_HasNoNote_WhenTheTargetIsNotReached()
    {
        state.SetTarget(2);

        Assert.IsEmpty(Result().FindAll("#result-note"));
    }

    [TestMethod]
    public void ResultPanel_WithASetSpeed_OnlyAddsWhatEachMachineMakes()
    {
        state.SetRpm(113);
        Assert.IsEmpty(Result().FindAll("#result-note"));

        state.SetCount(2);
        StringAssert.Contains(Result().Find("#result-note").TextContent, "Each machine makes 1.00/s.");
    }

    private IRenderedComponent<ResultPanel> Result(RateUnit unit = RateUnit.Second) =>
        Render<ResultPanel>(p => p.Add(c => c.State, state).Add(c => c.Unit, unit));
}
