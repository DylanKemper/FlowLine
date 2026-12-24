using Bunit;

using FlowLine.Web.Components;
using FlowLine.Web.State;

namespace FlowLine.Web.Tests.Layout;

[TestClass]
public sealed class MainLayoutTests : BunitContext
{
    public MainLayoutTests()
    {
        Services.AddFlowLine();
    }

    [TestMethod]
    public void Header_HasTheUnitSwitchAndTheCreateVersion()
    {
        var layout = this.RenderCalculatorInLayout();

        Assert.HasCount(1, layout.FindComponents<UnitSwitch>());
        Assert.HasCount(3, layout.FindAll("header [data-unit]"));
        StringAssert.Contains(layout.Find("header").TextContent, "Create 6.0.10");
    }

    [TestMethod]
    public void Header_MarksTheCurrentPage()
    {
        var link = this.RenderCalculatorInLayout().Find("nav a");

        Assert.AreEqual("Calculator", link.TextContent.Trim());
        Assert.AreEqual("page", link.GetAttribute("aria-current"));
    }

    [TestMethod]
    public void Links_NeverStartWithASlash()
    {
        // A leading slash skips the /FlowLine/ folder on GitHub Pages.
        foreach (var link in this.RenderCalculatorInLayout().FindAll("a"))
        {
            var href = link.GetAttribute("href");
            Assert.IsNotNull(href);
            Assert.IsFalse(href.StartsWith('/'), $"'{link.TextContent.Trim()}' links to {href}.");
        }
    }

    [TestMethod]
    public void Footer_HasTheDisclaimerAndCredits()
    {
        var footer = this.RenderCalculatorInLayout().Find("footer").TextContent;

        StringAssert.Contains(footer, "NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.");
        StringAssert.Contains(footer, "The Creators of Create");
    }

    [TestMethod]
    public void ThePage_HasOneMainAreaAndOneTopHeading()
    {
        var layout = this.RenderCalculatorInLayout();

        Assert.HasCount(1, layout.FindAll("main"));
        Assert.HasCount(1, layout.FindAll("main h1"));
    }
}
