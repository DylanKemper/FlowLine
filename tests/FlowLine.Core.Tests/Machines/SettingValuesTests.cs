using FlowLine.Core.Machines;

namespace FlowLine.Core.Tests.Machines;

[TestClass]
public class SettingValuesTests
{
    private static readonly IReadOnlyList<MachineSetting> Definitions =
    [
        new NumberSetting("stack", "Stack size", "items", Min: 1, Max: 64, Step: 1, Default: 16),
        new NumberSetting("speed", "Speed", "×", Min: 0.5, Max: 4, Step: 0.5, Default: 1),
        new ChoiceSetting("surface", "Works on", [new("depot", "Depot"), new("belt", "Belt")], Default: "depot"),
    ];

    private static SettingValues Values(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(v => v.Key, v => v.Value));

    [TestMethod]
    public void Resolve_FillsInDefaults()
    {
        var resolved = SettingValues.Empty.Resolve(Definitions);

        Assert.AreEqual(16, resolved.Number("stack"));
        Assert.AreEqual(1, resolved.Number("speed"));
        Assert.AreEqual("depot", resolved.Choice("surface"));
    }

    [TestMethod]
    public void Resolve_KeepsGivenValues()
    {
        var resolved = Values(("stack", "64"), ("surface", "belt")).Resolve(Definitions);

        Assert.AreEqual(64, resolved.Number("stack"));
        Assert.AreEqual(1, resolved.Number("speed"));
        Assert.AreEqual("belt", resolved.Choice("surface"));
    }

    [TestMethod]
    public void Number_ReadsDecimalPointInAnyCulture()
    {
        var original = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

            Assert.AreEqual(1.5, Values(("speed", "1.5")).Resolve(Definitions).Number("speed"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = original;
        }
    }

    [TestMethod]
    public void Resolve_WithNoDefinitions_AcceptsNoValues()
    {
        Assert.IsNotNull(SettingValues.Empty.Resolve([]));
    }

    [TestMethod]
    public void Resolve_UnknownKey_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => Values(("colour", "red")).Resolve(Definitions));

        Assert.Contains("colour", ex.Message);
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("65")]
    [DataRow("-1")]
    public void Resolve_NumberOutOfRange_FailsNamingIt(string value)
    {
        var ex = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Values(("stack", value)).Resolve(Definitions));

        Assert.Contains("stack", ex.Message);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("64")]
    public void Resolve_NumberAtEitherEndOfRange_IsAccepted(string value)
    {
        Assert.AreEqual(double.Parse(value), Values(("stack", value)).Resolve(Definitions).Number("stack"));
    }

    [TestMethod]
    [DataRow("16.5", "stack")]
    [DataRow("1.25", "speed")]
    public void Resolve_NumberBetweenSteps_FailsNamingIt(string value, string key)
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => Values((key, value)).Resolve(Definitions));

        Assert.Contains(key, ex.Message);
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("")]
    [DataRow("NaN")]
    [DataRow("1,5")]
    public void Resolve_NotANumber_FailsNamingIt(string value)
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => Values(("speed", value)).Resolve(Definitions));

        Assert.Contains("speed", ex.Message);
    }

    [TestMethod]
    public void Resolve_UnknownChoice_FailsNamingTheValue()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => Values(("surface", "chute")).Resolve(Definitions));

        Assert.Contains("chute", ex.Message);
    }

    [TestMethod]
    public void Number_ForAKeyThatWasNeverResolved_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => SettingValues.Empty.Number("stack"));

        Assert.Contains("stack", ex.Message);
    }

    [TestMethod]
    public void Choice_ForAKeyThatWasNeverResolved_FailsNamingIt()
    {
        var ex = Assert.ThrowsExactly<ArgumentException>(() => SettingValues.Empty.Choice("surface"));

        Assert.Contains("surface", ex.Message);
    }
}
