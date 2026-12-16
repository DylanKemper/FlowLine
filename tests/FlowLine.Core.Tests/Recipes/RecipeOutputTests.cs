using FlowLine.Core.Items;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Recipes;

[TestClass]
public class RecipeOutputTests
{
    private static readonly ItemId Flint = new("minecraft:flint");

    [TestMethod]
    [DataRow(1, 1.0, 1.0)]
    [DataRow(1, 0.1, 0.1)]
    [DataRow(2, 0.5, 1.0)]
    [DataRow(3, 0.25, 0.75)]
    public void ExpectedCount_IsCountTimesChance(int count, double chance, double expected)
    {
        Assert.AreEqual(expected, new RecipeOutput(Flint, count, chance).ExpectedCount, 1e-12);
    }

    [TestMethod]
    public void Chance_DefaultsToAlways()
    {
        Assert.AreEqual(1.0, new RecipeOutput(Flint, 1).Chance);
    }
}
