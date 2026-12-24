using Bunit;

using FlowLine.Core.Machines;
using FlowLine.Web.Components;
using FlowLine.Web.State;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.Tests.Components;

[TestClass]
public sealed class MachineListTests : BunitContext
{
    public MachineListTests()
    {
        Services.AddFlowLine();
    }

    [TestMethod]
    public void ListsEveryMachineInTheCatalog_AndMarksTheChosenOne()
    {
        var list = RenderList();
        var machines = Services.GetRequiredService<MachineCatalog>().All;

        CollectionAssert.AreEqual(
            machines.Select(m => m.Id).ToList(),
            list.FindAll("[data-machine]").Select(b => b.GetAttribute("data-machine")).ToList());
        Assert.AreEqual("true", list.Find("[data-machine=mechanical-press]").GetAttribute("aria-pressed"));
    }

    [TestMethod]
    public void ClickingTheChosenMachine_KeepsTheRecipe()
    {
        var state = Services.GetRequiredService<CalculatorState>();
        state.SelectRecipe("create:pressing/sugar_cane");

        RenderList().Find("[data-machine=mechanical-press]").Click();

        Assert.AreEqual("create:pressing/sugar_cane", state.Recipe.Id);
    }

    [TestMethod]
    public void MachinesStillToCome_AreDisabled_AndNeverRepeatOnesThatWork()
    {
        var soon = RenderList().FindAll("button[disabled]");
        var names = Services.GetRequiredService<MachineCatalog>().All.Select(m => m.Name);

        Assert.IsNotEmpty(soon);
        foreach (var button in soon)
        {
            StringAssert.EndsWith(button.TextContent.Trim(), "(soon)");
            Assert.DoesNotContain(button.TextContent.Replace("(soon)", "").Trim(), names);
        }
    }

    private IRenderedComponent<MachineList> RenderList() =>
        Render<MachineList>(p => p.Add(l => l.State, Services.GetRequiredService<CalculatorState>()));
}
