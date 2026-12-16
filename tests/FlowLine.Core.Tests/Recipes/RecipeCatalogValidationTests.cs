using System.Text.Json.Nodes;

using FlowLine.Core.Items;
using FlowLine.Core.Recipes;

namespace FlowLine.Core.Tests.Recipes;

/// <summary>
/// The rules every recipes.json must follow, checked on small samples. The catalog applies the
/// same rules when it loads the embedded file, so a bad generated file fails the build's tests.
/// </summary>
[TestClass]
public class RecipeCatalogValidationTests
{
    private const string ValidJson = """
        {
          "createVersion": "6.0.10",
          "items": [
            { "id": "minecraft:cobblestone", "name": "Cobblestone" },
            { "id": "minecraft:gravel", "name": "Gravel" },
            { "id": "minecraft:flint", "name": "Flint" }
          ],
          "recipes": [
            {
              "id": "create:crushing/cobblestone",
              "machine": "crushing-wheels",
              "ticks": 250,
              "inputs": [ { "item": "minecraft:cobblestone", "count": 1 } ],
              "outputs": [
                { "item": "minecraft:gravel", "count": 1 },
                { "item": "minecraft:flint", "count": 1, "chance": 0.1 }
              ]
            }
          ]
        }
        """;

    private static InvalidDataException Rejects(string json) =>
        Assert.ThrowsExactly<InvalidDataException>(() => RecipeCatalog.FromJson(json));

    [TestMethod]
    public void ValidSample_LoadsEveryField()
    {
        var catalog = RecipeCatalog.FromJson(ValidJson);
        var recipe = catalog.FindRecipe("create:crushing/cobblestone");

        Assert.AreEqual("6.0.10", catalog.CreateVersion);
        Assert.HasCount(3, catalog.Items);
        Assert.IsNotNull(recipe);
        Assert.AreEqual("crushing-wheels", recipe.Machine);
        Assert.AreEqual(250, recipe.DurationTicks);
        Assert.IsNull(recipe.Condition);
        Assert.AreEqual(new ItemAmount(new ItemId("minecraft:cobblestone"), 1), recipe.Inputs[0]);
        Assert.AreEqual(1.0, recipe.Outputs[0].Chance, "Chance defaults to 1 when left out.");
        Assert.AreEqual(0.1, recipe.Outputs[1].Chance);
    }

    [TestMethod]
    public void Condition_IsLoadedWhenPresent()
    {
        var json = ValidJson.Replace("\"ticks\": 250,", "\"ticks\": 250, \"condition\": \"heated\",");

        Assert.AreEqual("heated", RecipeCatalog.FromJson(json).FindRecipe("create:crushing/cobblestone")?.Condition);
    }

    [TestMethod]
    public void MissingCreateVersion_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"createVersion\": \"6.0.10\",", ""));
        Assert.Contains("createVersion", ex.Message);
    }

    [TestMethod]
    public void DuplicateItem_IsRejected()
    {
        var json = ValidJson.Replace(
            "{ \"id\": \"minecraft:flint\", \"name\": \"Flint\" }",
            "{ \"id\": \"minecraft:flint\", \"name\": \"Flint\" }, { \"id\": \"minecraft:flint\", \"name\": \"Flint again\" }");

        var ex = Rejects(json);
        Assert.Contains("minecraft:flint", ex.Message);
    }

    [TestMethod]
    public void ItemWithoutAName_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"name\": \"Gravel\"", "\"name\": \"\""));
        Assert.Contains("minecraft:gravel", ex.Message);
    }

    [TestMethod]
    public void DuplicateRecipe_IsRejected()
    {
        var root = JsonNode.Parse(ValidJson)!;
        var recipes = root["recipes"]!.AsArray();
        recipes.Add(recipes[0]!.DeepClone());

        var ex = Rejects(root.ToJsonString());
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    public void UnknownInputItem_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"item\": \"minecraft:cobblestone\"", "\"item\": \"minecraft:stone\""));
        Assert.Contains("minecraft:stone", ex.Message);
    }

    [TestMethod]
    public void UnknownOutputItem_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"item\": \"minecraft:gravel\"", "\"item\": \"minecraft:sand\""));
        Assert.Contains("minecraft:sand", ex.Message);
    }

    [TestMethod]
    public void BadlyFormedItemId_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"id\": \"minecraft:gravel\"", "\"id\": \"gravel\""));
        Assert.Contains("gravel", ex.Message);
    }

    [TestMethod]
    [DataRow("\"inputs\": [ { \"item\": \"minecraft:cobblestone\", \"count\": 1 } ]", "\"inputs\": [ { \"item\": \"minecraft:cobblestone\", \"count\": 0 } ]")]
    [DataRow("{ \"item\": \"minecraft:gravel\", \"count\": 1 }", "{ \"item\": \"minecraft:gravel\", \"count\": -1 }")]
    public void CountBelowOne_IsRejected(string find, string replace)
    {
        var ex = Rejects(ValidJson.Replace(find, replace));
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("-0.5")]
    [DataRow("1.5")]
    public void ChanceOutsideZeroToOne_IsRejected(string chance)
    {
        var ex = Rejects(ValidJson.Replace("\"chance\": 0.1", "\"chance\": " + chance));
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("-20")]
    public void TicksBelowOne_AreRejected(string ticks)
    {
        var ex = Rejects(ValidJson.Replace("\"ticks\": 250", "\"ticks\": " + ticks));
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    public void RecipeWithoutInputs_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"inputs\": [ { \"item\": \"minecraft:cobblestone\", \"count\": 1 } ]", "\"inputs\": []"));
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    public void RecipeWithoutOutputs_IsRejected()
    {
        var start = ValidJson.IndexOf("\"outputs\": [", StringComparison.Ordinal);
        var end = ValidJson.IndexOf(']', start) + 1;
        var ex = Rejects(ValidJson[..start] + "\"outputs\": []" + ValidJson[end..]);
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }

    [TestMethod]
    public void RecipeWithoutAMachine_IsRejected()
    {
        var ex = Rejects(ValidJson.Replace("\"machine\": \"crushing-wheels\"", "\"machine\": \"\""));
        Assert.Contains("create:crushing/cobblestone", ex.Message);
    }
}
