using System.Globalization;

using FlowLine.Core.Items;
using FlowLine.Core.Machines;
using FlowLine.Core.Recipes;
using FlowLine.Web.State;

using Microsoft.Extensions.DependencyInjection;

namespace FlowLine.Web.Tests.State;

[TestClass]
public sealed class ItemIconsTests
{
    private static readonly RecipeCatalog Recipes = new();

    [TestMethod]
    [DataRow("minecraft:iron_ingot", "Iron Ingot", "II")]
    [DataRow("minecraft:dirt_path", "Dirt Path", "DP")]
    [DataRow("create:pulp", "Pulp", "Pu")]
    public void KnownItems_UseTheirNameAndInitials(string id, string name, string initials)
    {
        var icon = new ItemIcons(Recipes).For(new ItemId(id));

        Assert.AreEqual(name, icon.Name);
        Assert.AreEqual(initials, icon.Initials);
    }

    [TestMethod]
    public void UnknownItems_StillGetAnIcon()
    {
        var icon = new ItemIcons(Recipes).For(new ItemId("create:not_added_yet"));

        Assert.AreEqual("create:not_added_yet", icon.Name);
        Assert.AreEqual("NA", icon.Initials);
        StringAssert.StartsWith(icon.Background, "#");
    }

    [TestMethod]
    public void EveryRecipeItem_HasReadableInitials()
    {
        var icons = new ItemIcons(Recipes);
        var items = new MachineCatalog().All
            .SelectMany(m => Recipes.ForMachine(m.Id))
            .SelectMany(r => r.Inputs.Select(i => i.Item).Concat(r.Outputs.Select(o => o.Item)))
            .Distinct();

        foreach (var icon in items.Select(icons.For))
        {
            var contrast = Contrast(icon.Background, icon.Ink);
            Assert.IsGreaterThanOrEqualTo(4.5, contrast, $"{icon.Name} has a contrast of {contrast:0.0}.");
        }
    }

    [TestMethod]
    public void AddFlowLine_RegistersTheIcons()
    {
        using var provider = new ServiceCollection().AddFlowLine().BuildServiceProvider();

        Assert.IsNotNull(provider.GetService<ItemIcons>());
    }

    /// <summary>The WCAG contrast ratio between two colours such as "#1A1A1A".</summary>
    private static double Contrast(string first, string second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string colour)
    {
        double Channel(int start)
        {
            var value = int.Parse(colour.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }
}
