using Bunit;

using FlowLine.Web.Components;

namespace FlowLine.Web.Tests.Components;

[TestClass]
public sealed class NumberFieldTests : BunitContext
{
    private const string Help = "Type a number.";
    private const string Error = "Enter a whole number from 1 to 10.";

    private readonly List<double> received = [];

    /// <summary>A whole-number field from 1 to 10. Changes are recorded in <see cref="received"/>.</summary>
    private IRenderedComponent<NumberField> RenderField(double value = 5, int decimals = 0, double step = 1, double? sliderMax = null) =>
        Render<NumberField>(parameters => parameters
            .Add(f => f.Id, "size")
            .Add(f => f.Label, "Size")
            .Add(f => f.Help, Help)
            .Add(f => f.Error, Error)
            .Add(f => f.Value, value)
            .Add(f => f.ValueChanged, received.Add)
            .Add(f => f.Min, 1)
            .Add(f => f.Max, 10)
            .Add(f => f.Decimals, decimals)
            .Add(f => f.Step, step)
            .Add(f => f.SliderMax, sliderMax)
            .Add(f => f.SliderUnit, "blocks"));

    [TestMethod]
    public void LabelsAndDescribesTheBox()
    {
        var field = RenderField();

        Assert.AreEqual("Size", field.Find("label[for=size]").TextContent);
        Assert.AreEqual("size-help", field.Find("#size").GetAttribute("aria-describedby"));
        Assert.AreEqual(Help, field.Find("#size-help").TextContent);
    }

    [TestMethod]
    [DataRow(5.0, 0, "5")]
    [DataRow(1.5, 2, "1.50")]
    [DataRow(1.81818, 2, "1.82")]
    public void ShowsTheValueWithItsDecimals(double value, int decimals, string expected)
    {
        var field = RenderField(value, decimals);

        Assert.AreEqual(expected, field.Find("#size").GetAttribute("value"));
    }

    [TestMethod]
    [DataRow("7", 0, 7.0)]
    [DataRow(" 7 ", 0, 7.0)]
    [DataRow("1", 0, 1.0)]
    [DataRow("10", 0, 10.0)]
    [DataRow("2.25", 2, 2.25)]
    public void TypingAGoodNumber_ReportsIt(string text, int decimals, double expected)
    {
        var field = RenderField(decimals: decimals);

        field.Find("#size").Change(text);

        CollectionAssert.AreEqual(new[] { expected }, received);
        Assert.AreEqual("false", field.Find("#size").GetAttribute("aria-invalid"));
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("fast", 0)]
    [DataRow("0", 0)]
    [DataRow("11", 0)]
    [DataRow("-3", 0)]
    [DataRow("2.5", 0)]
    [DataRow("1,5", 2)]
    [DataRow("NaN", 2)]
    public void TypingABadNumber_KeepsTheTextAndShowsTheError(string text, int decimals)
    {
        var field = RenderField(decimals: decimals);

        field.Find("#size").Change(text);

        Assert.IsEmpty(received);
        Assert.AreEqual(text, field.Find("#size").GetAttribute("value") ?? "");
        Assert.AreEqual("true", field.Find("#size").GetAttribute("aria-invalid"));
        Assert.AreEqual(Error, field.Find("#size-help").TextContent);
    }

    [TestMethod]
    public void TypingAGoodNumberAfterABadOne_ClearsTheError()
    {
        var field = RenderField();

        field.Find("#size").Change("fast");
        field.Find("#size").Change("5");

        Assert.AreEqual("5", field.Find("#size").GetAttribute("value"));
        Assert.AreEqual("false", field.Find("#size").GetAttribute("aria-invalid"));
        Assert.AreEqual(Help, field.Find("#size-help").TextContent);
    }

    [TestMethod]
    public void ANewValueFromThePage_ReplacesBadText()
    {
        var field = RenderField();
        field.Find("#size").Change("fast");

        field.Render(parameters => parameters.Add(f => f.Value, 8));

        Assert.AreEqual("8", field.Find("#size").GetAttribute("value"));
        Assert.AreEqual("false", field.Find("#size").GetAttribute("aria-invalid"));
    }

    [TestMethod]
    [DataRow(5.0, 0, 1.0, "#size-less", 4.0)]
    [DataRow(5.0, 0, 1.0, "#size-more", 6.0)]
    [DataRow(1.2, 2, 0.1, "#size-more", 1.3)]
    [DataRow(1.81818, 2, 0.1, "#size-more", 1.92)]
    [DataRow(2.0, 0, 5.0, "#size-less", 1.0)]
    [DataRow(9.0, 0, 5.0, "#size-more", 10.0)]
    public void Buttons_StepTheValue_AndStopAtTheLimits(double value, int decimals, double step, string button, double expected)
    {
        var field = RenderField(value, decimals, step);

        field.Find(button).Click();

        CollectionAssert.AreEqual(new[] { expected }, received);
    }

    [TestMethod]
    public void Buttons_AreDisabledAtTheLimits()
    {
        var lowest = RenderField(value: 1);
        var highest = RenderField(value: 10);

        Assert.IsTrue(lowest.Find("#size-less").HasAttribute("disabled"));
        Assert.IsFalse(lowest.Find("#size-more").HasAttribute("disabled"));
        Assert.IsFalse(highest.Find("#size-less").HasAttribute("disabled"));
        Assert.IsTrue(highest.Find("#size-more").HasAttribute("disabled"));
    }

    [TestMethod]
    public void WithoutASliderMax_ThereIsNoSlider()
    {
        var field = RenderField();

        Assert.HasCount(1, field.FindAll("#size"));
        Assert.IsEmpty(field.FindAll("#size-slider"));
    }

    [TestMethod]
    public void Slider_IsLabelled_AndReportsEachMove()
    {
        var field = RenderField(sliderMax: 10);
        var slider = field.Find("#size-slider");

        Assert.AreEqual("Size", slider.GetAttribute("aria-label"));
        Assert.AreEqual("5 blocks", slider.GetAttribute("aria-valuetext"));

        slider.Input("9");

        CollectionAssert.AreEqual(new[] { 9.0 }, received);
    }
}
