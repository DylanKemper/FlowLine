using FlowLine.Core.Items;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Recipes;

/// <summary>Tests against the recipes.json embedded in Core.</summary>
[TestClass]
public class RecipeCatalogTests
{
    // Milestone 1 machines. Replaced by the real MachineCatalog once the press is added in step 5.
    private static readonly string[] KnownMachineIds =
    [
        "mechanical-press", "crushing-wheels", "millstone",
        "mechanical-mixer", "mechanical-saw", "encased-fan",
    ];

    private static readonly ItemId IronIngot = new("minecraft:iron_ingot");
    private static readonly ItemId IronSheet = new("create:iron_sheet");
    private const string IronSheetRecipe = "create:pressing/iron_ingot";

    private static readonly RecipeCatalog Catalog = new();

    [TestMethod]
    public void EmbeddedFile_IsForCreate6010()
    {
        Assert.AreEqual("6.0.10", Catalog.CreateVersion);
    }

    [TestMethod]
    public void EmbeddedFile_HasRecipesAndItems()
    {
        Assert.IsNotEmpty(Catalog.Recipes);
        Assert.IsNotEmpty(Catalog.Items);
    }

    [TestMethod]
    public void EveryRecipe_UsesAKnownMachine()
    {
        foreach (var recipe in Catalog.Recipes)
        {
            CollectionAssert.Contains(KnownMachineIds, recipe.Machine, $"Recipe {recipe.Id} uses unknown machine '{recipe.Machine}'.");
        }
    }

    [TestMethod]
    public void IronSheetRecipe_IsLoadedCorrectly()
    {
        var recipe = Catalog.FindRecipe(IronSheetRecipe);

        Assert.IsNotNull(recipe);
        Assert.AreEqual("mechanical-press", recipe.Machine);
        Assert.IsNull(recipe.DurationTicks, "The press's speed depends on RPM only.");
        Assert.IsNull(recipe.Condition);
        Assert.HasCount(1, recipe.Inputs);
        Assert.AreEqual(new ItemAmount(IronIngot, 1), recipe.Inputs[0]);
        Assert.HasCount(1, recipe.Outputs);
        Assert.AreEqual(new RecipeOutput(IronSheet, 1, 1.0), recipe.Outputs[0]);
    }

    [TestMethod]
    public void FindItem_ReturnsTheItemWithItsName()
    {
        Assert.AreEqual("Iron Sheet", Catalog.FindItem(IronSheet)?.Name);
    }

    [TestMethod]
    public void FindItem_ReturnsNull_ForAnUnknownItem()
    {
        Assert.IsNull(Catalog.FindItem(new ItemId("minecraft:not_an_item")));
    }

    [TestMethod]
    public void FindRecipe_ReturnsNull_ForAnUnknownRecipe()
    {
        Assert.IsNull(Catalog.FindRecipe("create:pressing/not_a_recipe"));
    }

    [TestMethod]
    public void ForMachine_ListsThatMachinesRecipes()
    {
        var recipes = Catalog.ForMachine("mechanical-press");

        Assert.IsTrue(recipes.Any(r => r.Id == IronSheetRecipe));
        Assert.IsTrue(recipes.All(r => r.Machine == "mechanical-press"));
    }

    [TestMethod]
    public void ForMachine_IsEmpty_ForAnUnknownMachine()
    {
        Assert.IsEmpty(Catalog.ForMachine("not-a-machine"));
    }

    [TestMethod]
    public void Producing_ListsRecipesThatOutputTheItem()
    {
        var recipes = Catalog.Producing(IronSheet);

        Assert.IsTrue(recipes.Any(r => r.Id == IronSheetRecipe));
        Assert.IsTrue(recipes.All(r => r.Outputs.Any(o => o.Item == IronSheet)));
    }

    [TestMethod]
    public void Producing_IsEmpty_ForAnItemNothingMakes()
    {
        Assert.IsEmpty(Catalog.Producing(new ItemId("minecraft:not_an_item")));
    }
}
