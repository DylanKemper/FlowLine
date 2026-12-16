using FlowLine.Core.Items;
using FlowLine.Core.Recipes;

namespace FlowLine.RecipeImport.Tests;

/// <summary>
/// Converts small samples shaped like Create 6.0.10's generated recipe files
/// (src/generated/resources/data/create/recipe/...) into FlowLine's recipes.json.
/// </summary>
[TestClass]
public class RecipeImporterTests
{
    private static readonly Dictionary<string, string> Machines = new()
    {
        ["create:pressing"] = "mechanical-press",
        ["create:crushing"] = "crushing-wheels",
        ["create:mixing"] = "mechanical-mixer",
    };

    private static readonly Dictionary<string, string> TagItems = new()
    {
        ["c:ingots/iron"] = "minecraft:iron_ingot",
        ["c:ingots/copper"] = "minecraft:copper_ingot",
        ["c:ingots/zinc"] = "create:zinc_ingot",
    };

    private static readonly Dictionary<string, string> ItemNames = new()
    {
        ["minecraft:iron_ingot"] = "Iron Ingot",
        ["create:iron_sheet"] = "Iron Sheet",
        ["minecraft:sugar_cane"] = "Sugar Cane",
        ["minecraft:paper"] = "Paper",
        ["minecraft:iron_ore"] = "Iron Ore",
        ["create:crushed_raw_iron"] = "Crushed Raw Iron",
        ["create:experience_nugget"] = "Nugget of Experience",
        ["minecraft:cobblestone"] = "Cobblestone",
        ["minecraft:copper_ingot"] = "Copper Ingot",
        ["create:zinc_ingot"] = "Zinc Ingot",
        ["create:brass_ingot"] = "Brass Ingot",
        ["minecraft:diamond"] = "Diamond",
    };

    private static readonly ImportSettings Settings = new("6.0.10", Machines, TagItems, ItemNames);

    private const string IronSheet = """
        {
          "type": "create:pressing",
          "ingredients": [ { "tag": "c:ingots/iron" } ],
          "results": [ { "id": "create:iron_sheet" } ]
        }
        """;

    private const string Paper = """
        {
          "type": "create:pressing",
          "ingredients": [ { "item": "minecraft:sugar_cane" } ],
          "results": [ { "id": "minecraft:paper" } ]
        }
        """;

    private const string CrushedIron = """
        {
          "type": "create:crushing",
          "ingredients": [ { "item": "minecraft:iron_ore" } ],
          "processing_time": 250,
          "results": [
            { "id": "create:crushed_raw_iron" },
            { "chance": 0.75, "id": "create:crushed_raw_iron" },
            { "chance": 0.75, "id": "create:experience_nugget" },
            { "chance": 0.125, "id": "minecraft:cobblestone" }
          ]
        }
        """;

    private const string Brass = """
        {
          "type": "create:mixing",
          "heat_requirement": "heated",
          "ingredients": [ { "tag": "c:ingots/copper" }, { "tag": "c:ingots/zinc" } ],
          "results": [ { "count": 2, "id": "create:brass_ingot" } ]
        }
        """;

    private static SourceFile File(string path, string json) => new(path, json);

    private static RecipeCatalog ImportCatalog(params SourceFile[] files) =>
        RecipeCatalog.FromJson(RecipeImporter.Import(files, Settings).Json);

    private static InvalidDataException Fails(params SourceFile[] files) =>
        Assert.ThrowsExactly<InvalidDataException>(() => RecipeImporter.Import(files, Settings));

    [TestMethod]
    public void TagIngredient_BecomesTheChosenItem()
    {
        var catalog = ImportCatalog(File("create/recipe/pressing/iron_ingot.json", IronSheet));
        var recipe = catalog.FindRecipe("create:pressing/iron_ingot");

        Assert.AreEqual("6.0.10", catalog.CreateVersion);
        Assert.IsNotNull(recipe);
        Assert.AreEqual("mechanical-press", recipe.Machine);
        Assert.IsNull(recipe.DurationTicks);
        Assert.IsNull(recipe.Condition);
        Assert.HasCount(1, recipe.Inputs);
        Assert.AreEqual(new ItemAmount(new ItemId("minecraft:iron_ingot"), 1), recipe.Inputs[0]);
        Assert.HasCount(1, recipe.Outputs);
        Assert.AreEqual(new RecipeOutput(new ItemId("create:iron_sheet"), 1, 1.0), recipe.Outputs[0]);
    }

    [TestMethod]
    public void ItemIngredient_IsUsedAsIs()
    {
        var recipe = ImportCatalog(File("create/recipe/pressing/sugar_cane.json", Paper))
            .FindRecipe("create:pressing/sugar_cane");

        Assert.AreEqual(new ItemAmount(new ItemId("minecraft:sugar_cane"), 1), recipe?.Inputs[0]);
    }

    [TestMethod]
    [DataRow("create/recipe/pressing/iron_ingot.json")]
    [DataRow("create\\recipe\\pressing\\iron_ingot.json")]
    public void RecipeId_ComesFromThePath(string path)
    {
        var result = RecipeImporter.Import([File(path, IronSheet)], Settings);

        CollectionAssert.AreEqual(new[] { "create:pressing/iron_ingot" }, result.ImportedIds.ToArray());
    }

    [TestMethod]
    public void ProcessingTime_BecomesTicks()
    {
        var recipe = ImportCatalog(File("create/recipe/crushing/iron_ore.json", CrushedIron))
            .FindRecipe("create:crushing/iron_ore");

        Assert.AreEqual(250, recipe?.DurationTicks);
    }

    [TestMethod]
    public void ResultChances_AreKept_AndRepeatedResultsStaySeparate()
    {
        var recipe = ImportCatalog(File("create/recipe/crushing/iron_ore.json", CrushedIron))
            .FindRecipe("create:crushing/iron_ore");

        Assert.IsNotNull(recipe);
        CollectionAssert.AreEqual(
            new[]
            {
                new RecipeOutput(new ItemId("create:crushed_raw_iron"), 1, 1.0),
                new RecipeOutput(new ItemId("create:crushed_raw_iron"), 1, 0.75),
                new RecipeOutput(new ItemId("create:experience_nugget"), 1, 0.75),
                new RecipeOutput(new ItemId("minecraft:cobblestone"), 1, 0.125),
            },
            recipe.Outputs.ToArray());
    }

    [TestMethod]
    public void ResultCount_IsKept()
    {
        var recipe = ImportCatalog(File("create/recipe/mixing/brass_ingot.json", Brass))
            .FindRecipe("create:mixing/brass_ingot");

        Assert.AreEqual(new RecipeOutput(new ItemId("create:brass_ingot"), 2, 1.0), recipe?.Outputs[0]);
    }

    [TestMethod]
    public void HeatRequirement_BecomesTheCondition()
    {
        var recipe = ImportCatalog(File("create/recipe/mixing/brass_ingot.json", Brass))
            .FindRecipe("create:mixing/brass_ingot");

        Assert.AreEqual("heated", recipe?.Condition);
    }

    [TestMethod]
    public void RepeatedIngredients_AreCombinedIntoOneCount()
    {
        const string json = """
            {
              "type": "create:mixing",
              "ingredients": [ { "tag": "c:ingots/copper" }, { "item": "minecraft:copper_ingot" }, { "tag": "c:ingots/zinc" } ],
              "results": [ { "id": "create:brass_ingot" } ]
            }
            """;

        var recipe = ImportCatalog(File("create/recipe/mixing/test.json", json)).FindRecipe("create:mixing/test");

        Assert.IsNotNull(recipe);
        CollectionAssert.AreEquivalent(
            new[]
            {
                new ItemAmount(new ItemId("minecraft:copper_ingot"), 2),
                new ItemAmount(new ItemId("create:zinc_ingot"), 1),
            },
            recipe.Inputs.ToArray());
    }

    [TestMethod]
    public void RecipesThatNeedOtherMods_AreSkipped()
    {
        const string json = """
            {
              "neoforge:conditions": [ { "type": "neoforge:mod_loaded", "modid": "immersiveengineering" } ],
              "type": "create:pressing",
              "ingredients": [ { "tag": "c:ingots/steel" } ],
              "results": [ { "id": "immersiveengineering:plate_steel" } ]
            }
            """;

        var result = RecipeImporter.Import(
            [
                File("create/recipe/pressing/iron_ingot.json", IronSheet),
                File("create/recipe/pressing/compat/immersiveengineering/plate_steel.json", json),
            ],
            Settings);

        CollectionAssert.AreEqual(new[] { "create:pressing/iron_ingot" }, result.ImportedIds.ToArray());
        var skipped = result.Skipped.Single();
        Assert.AreEqual("create:pressing/compat/immersiveengineering/plate_steel", skipped.Id);
        Assert.Contains("mod", skipped.Reason);
    }

    private static string Conditional(string condition) => $$"""
        {
          "neoforge:conditions": [ {{condition}} ],
          "type": "create:pressing",
          "ingredients": [ { "tag": "c:ingots/iron" } ],
          "results": [ { "id": "create:iron_sheet" } ]
        }
        """;

    [TestMethod]
    [DataRow("""{ "type": "neoforge:not", "value": { "type": "neoforge:mod_loaded", "modid": "environmental" } }""")]
    [DataRow("""{ "type": "neoforge:mod_loaded", "modid": "create" }""")]
    [DataRow("""{ "type": "neoforge:mod_loaded", "modid": "minecraft" }""")]
    [DataRow("""{ "type": "neoforge:true" }""")]
    [DataRow("""{ "type": "neoforge:and", "values": [ { "type": "neoforge:mod_loaded", "modid": "create" }, { "type": "neoforge:not", "value": { "type": "neoforge:mod_loaded", "modid": "quark" } } ] }""")]
    [DataRow("""{ "type": "neoforge:or", "values": [ { "type": "neoforge:mod_loaded", "modid": "quark" }, { "type": "neoforge:mod_loaded", "modid": "create" } ] }""")]
    public void ConditionsThatHoldInBaseCreate_KeepTheRecipe(string condition)
    {
        var result = RecipeImporter.Import([File("create/recipe/pressing/iron_ingot.json", Conditional(condition))], Settings);

        CollectionAssert.AreEqual(new[] { "create:pressing/iron_ingot" }, result.ImportedIds.ToArray());
        Assert.IsEmpty(result.Skipped);
    }

    [TestMethod]
    [DataRow("""{ "type": "neoforge:not", "value": { "type": "neoforge:mod_loaded", "modid": "create" } }""")]
    [DataRow("""{ "type": "neoforge:false" }""")]
    [DataRow("""{ "type": "neoforge:and", "values": [ { "type": "neoforge:mod_loaded", "modid": "create" }, { "type": "neoforge:mod_loaded", "modid": "quark" } ] }""")]
    [DataRow("""{ "type": "neoforge:or", "values": [ { "type": "neoforge:mod_loaded", "modid": "quark" }, { "type": "neoforge:mod_loaded", "modid": "mekanism" } ] }""")]
    public void ConditionsThatFailInBaseCreate_SkipTheRecipe(string condition)
    {
        var result = RecipeImporter.Import([File("create/recipe/pressing/iron_ingot.json", Conditional(condition))], Settings);

        Assert.IsEmpty(result.ImportedIds);
        Assert.Contains("mod", result.Skipped.Single().Reason);
    }

    [TestMethod]
    public void ConditionFlowLineCantCheck_SkipsTheRecipeNamingIt()
    {
        var json = Conditional("""{ "type": "neoforge:tag_empty", "tag": "c:ingots/silver" }""");

        var result = RecipeImporter.Import([File("create/recipe/pressing/iron_ingot.json", json)], Settings);

        Assert.IsEmpty(result.ImportedIds);
        Assert.Contains("neoforge:tag_empty", result.Skipped.Single().Reason);
    }

    [TestMethod]
    public void ListOfChoices_UsesTheFirstChoice()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ [ { "item": "minecraft:sugar_cane" }, { "item": "minecraft:iron_ore" } ] ],
              "results": [ { "id": "minecraft:paper" } ]
            }
            """;

        var recipe = ImportCatalog(File("create/recipe/pressing/choices.json", json)).FindRecipe("create:pressing/choices");

        Assert.IsNotNull(recipe);
        Assert.HasCount(1, recipe.Inputs);
        Assert.AreEqual(new ItemAmount(new ItemId("minecraft:sugar_cane"), 1), recipe.Inputs[0]);
    }

    [TestMethod]
    public void ListOfChoices_ResolvesATagAsTheFirstChoice()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ [ { "tag": "c:ingots/iron" }, { "item": "minecraft:sugar_cane" } ] ],
              "results": [ { "id": "create:iron_sheet" } ]
            }
            """;

        var recipe = ImportCatalog(File("create/recipe/pressing/choices.json", json)).FindRecipe("create:pressing/choices");

        Assert.AreEqual(new ItemAmount(new ItemId("minecraft:iron_ingot"), 1), recipe?.Inputs[0]);
    }

    [TestMethod]
    public void EmptyListOfChoices_FailsNamingTheRecipe()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ [] ],
              "results": [ { "id": "create:iron_sheet" } ]
            }
            """;

        var ex = Fails(File("create/recipe/pressing/empty_choices.json", json));

        Assert.Contains("create:pressing/empty_choices", ex.Message);
    }

    [TestMethod]
    public void RecipeTypesWithoutAMachine_AreSkipped()
    {
        const string json = """
            {
              "type": "create:cutting",
              "ingredients": [ { "item": "minecraft:iron_ore" } ],
              "processing_time": 50,
              "results": [ { "id": "minecraft:cobblestone" } ]
            }
            """;

        var result = RecipeImporter.Import([File("create/recipe/cutting/test.json", json)], Settings);

        Assert.IsEmpty(result.ImportedIds);
        var skipped = result.Skipped.Single();
        Assert.AreEqual("create:cutting/test", skipped.Id);
        Assert.Contains("create:cutting", skipped.Reason);
    }

    [TestMethod]
    public void RecipesWithFluids_AreSkipped()
    {
        const string json = """
            {
              "type": "create:mixing",
              "heat_requirement": "superheated",
              "ingredients": [ { "tag": "c:ingots/iron" } ],
              "results": [ { "amount": 50, "id": "minecraft:lava" } ]
            }
            """;

        var result = RecipeImporter.Import([File("create/recipe/mixing/lava_test.json", json)], Settings);

        Assert.IsEmpty(result.ImportedIds);
        Assert.Contains("fluid", result.Skipped.Single().Reason);
    }

    [TestMethod]
    public void FilesOutsideTheRecipeFolder_AreIgnored()
    {
        var result = RecipeImporter.Import(
            [
                File("create/recipe/pressing/iron_ingot.json", IronSheet),
                File("create/advancement/recipes/misc/iron_sheet.json", "{ \"criteria\": {} }"),
                File("create/tags/item/plates.json", "{ \"values\": [] }"),
            ],
            Settings);

        CollectionAssert.AreEqual(new[] { "create:pressing/iron_ingot" }, result.ImportedIds.ToArray());
        Assert.IsEmpty(result.Skipped);
    }

    [TestMethod]
    public void UnknownTag_FailsNamingTheTagAndRecipe()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ { "tag": "c:ingots/gold" } ],
              "results": [ { "id": "create:iron_sheet" } ]
            }
            """;

        var ex = Fails(File("create/recipe/pressing/gold_ingot.json", json));

        Assert.Contains("c:ingots/gold", ex.Message);
        Assert.Contains("create:pressing/gold_ingot", ex.Message);
    }

    [TestMethod]
    public void ItemWithoutAName_FailsNamingTheItem()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ { "tag": "c:ingots/iron" } ],
              "results": [ { "id": "create:golden_sheet" } ]
            }
            """;

        var ex = Fails(File("create/recipe/pressing/test.json", json));

        Assert.Contains("create:golden_sheet", ex.Message);
    }

    [TestMethod]
    public void UnrecognisedIngredient_FailsNamingTheRecipe()
    {
        const string json = """
            {
              "type": "create:pressing",
              "ingredients": [ { "type": "neoforge:compound", "children": [] } ],
              "results": [ { "id": "create:iron_sheet" } ]
            }
            """;

        var ex = Fails(File("create/recipe/pressing/odd.json", json));

        Assert.Contains("create:pressing/odd", ex.Message);
    }

    [TestMethod]
    public void OnlyItemsUsedByImportedRecipes_AreListed()
    {
        var catalog = ImportCatalog(File("create/recipe/pressing/iron_ingot.json", IronSheet));

        CollectionAssert.AreEquivalent(
            new[] { "minecraft:iron_ingot", "create:iron_sheet" },
            catalog.Items.Select(i => i.Id.Value).ToArray());
        Assert.AreEqual("Iron Sheet", catalog.FindItem(new ItemId("create:iron_sheet"))?.Name);
    }

    [TestMethod]
    public void Output_IsSortedAndTheSameEveryRun()
    {
        SourceFile[] files =
        [
            File("create/recipe/pressing/sugar_cane.json", Paper),
            File("create/recipe/pressing/iron_ingot.json", IronSheet),
        ];
        SourceFile[] reversed = [files[1], files[0]];

        var first = RecipeImporter.Import(files, Settings);
        var second = RecipeImporter.Import(reversed, Settings);

        Assert.AreEqual(first.Json, second.Json, "The file order must not change the output, so reruns give clean diffs.");
        CollectionAssert.AreEqual(
            new[] { "create:pressing/iron_ingot", "create:pressing/sugar_cane" },
            RecipeCatalog.FromJson(first.Json).Recipes.Select(r => r.Id).ToArray());
    }
}
