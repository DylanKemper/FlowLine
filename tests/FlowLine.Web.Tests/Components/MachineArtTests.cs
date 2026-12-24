using Bunit;

using FlowLine.Web.Components;

namespace FlowLine.Web.Tests.Components;

[TestClass]
public sealed class MachineArtTests : BunitContext
{
    [TestMethod]
    [DataRow(64, "2.40s")]
    [DataRow(128, "1.20s")]
    [DataRow(256, "0.60s")]
    public void TheCog_TurnsFasterAtHigherRpm(int rpm, string expected)
    {
        var style = RenderArt("mechanical-press", rpm).Find(".cog").GetAttribute("style");

        StringAssert.Contains(style, $"animation-duration: {expected}");
    }

    [TestMethod]
    public void AtZeroRpm_TheCogStandsStill()
    {
        var style = RenderArt("mechanical-press", 0).Find(".cog").GetAttribute("style");

        StringAssert.Contains(style, "animation: none");
    }

    [TestMethod]
    public void TheDrawing_IsHiddenFromScreenReaders()
    {
        var art = RenderArt("mechanical-press", 64);

        Assert.HasCount(2, art.FindAll("svg"));
        Assert.AreEqual("true", art.Find(".machine-art").GetAttribute("aria-hidden"));
    }

    [TestMethod]
    public void AMachineWithoutADrawing_StillShowsTheCog()
    {
        var art = RenderArt("not-drawn-yet", 64);

        Assert.HasCount(1, art.FindAll("svg"));
        Assert.HasCount(1, art.FindAll(".cog"));
    }

    private IRenderedComponent<MachineArt> RenderArt(string machineId, int rpm) =>
        Render<MachineArt>(p => p.Add(a => a.MachineId, machineId).Add(a => a.Rpm, rpm));
}
