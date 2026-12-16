using System.Text.Json;

using FlowLine.Core.Items;

namespace FlowLine.Core.Recipes;

/// <summary>
/// Every item and recipe FlowLine knows, loaded from recipes.json (decision D9).
/// The data is checked as it loads: anything wrong stops loading with an
/// <see cref="InvalidDataException"/> that names the item or recipe at fault.
/// </summary>
public sealed class RecipeCatalog
{
    private const string ResourceName = "FlowLine.Core.Recipes.recipes.json";

    private readonly Dictionary<ItemId, Item> itemsById;
    private readonly Dictionary<string, Recipe> recipesById;

    /// <summary>Loads the recipes.json embedded in Core.</summary>
    public RecipeCatalog()
        : this(LoadEmbedded())
    {
    }

    private RecipeCatalog(RecipeFileJson file)
    {
        if (string.IsNullOrWhiteSpace(file.CreateVersion))
        {
            throw new InvalidDataException("recipes.json has no createVersion.");
        }

        CreateVersion = file.CreateVersion;
        itemsById = ReadItems(file.Items ?? []);
        recipesById = ReadRecipes(file.Recipes ?? [], itemsById);
        Items = [.. itemsById.Values];
        Recipes = [.. recipesById.Values];
    }

    /// <summary>The Create version the data was taken from, such as "6.0.10".</summary>
    public string CreateVersion { get; }

    public IReadOnlyList<Item> Items { get; }

    public IReadOnlyList<Recipe> Recipes { get; }

    /// <summary>Loads a catalog from recipes.json text.</summary>
    public static RecipeCatalog FromJson(string json)
    {
        try
        {
            return new RecipeCatalog(
                JsonSerializer.Deserialize(json, RecipeJsonContext.Default.RecipeFileJson)
                    ?? throw new InvalidDataException("recipes.json is empty."));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"recipes.json isn't valid JSON: {ex.Message}", ex);
        }
    }

    public Item? FindItem(ItemId id) => itemsById.GetValueOrDefault(id);

    public Recipe? FindRecipe(string id) => recipesById.GetValueOrDefault(id);

    public IReadOnlyList<Recipe> ForMachine(string machineId) =>
        [.. Recipes.Where(r => r.Machine == machineId)];

    public IReadOnlyList<Recipe> Producing(ItemId item) =>
        [.. Recipes.Where(r => r.Outputs.Any(o => o.Item == item))];

    private static RecipeFileJson LoadEmbedded()
    {
        using var stream = typeof(RecipeCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"{ResourceName} is not embedded in FlowLine.Core.");
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();

        try
        {
            return JsonSerializer.Deserialize(json, RecipeJsonContext.Default.RecipeFileJson)
                ?? throw new InvalidDataException("recipes.json is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"recipes.json isn't valid JSON: {ex.Message}", ex);
        }
    }

    private static Dictionary<ItemId, Item> ReadItems(List<ItemJson> items)
    {
        var result = new Dictionary<ItemId, Item>();
        foreach (var json in items)
        {
            var id = ParseItemId(json.Id, "the item list");
            if (string.IsNullOrWhiteSpace(json.Name))
            {
                throw new InvalidDataException($"Item {id} has no name.");
            }

            if (!result.TryAdd(id, new Item(id, json.Name)))
            {
                throw new InvalidDataException($"Item {id} is listed more than once.");
            }
        }

        return result;
    }

    private static Dictionary<string, Recipe> ReadRecipes(List<RecipeJson> recipes, Dictionary<ItemId, Item> items)
    {
        var result = new Dictionary<string, Recipe>();
        foreach (var json in recipes)
        {
            var recipe = ReadRecipe(json, items);
            if (!result.TryAdd(recipe.Id, recipe))
            {
                throw new InvalidDataException($"Recipe {recipe.Id} is listed more than once.");
            }
        }

        return result;
    }

    private static Recipe ReadRecipe(RecipeJson json, Dictionary<ItemId, Item> items)
    {
        if (string.IsNullOrWhiteSpace(json.Id))
        {
            throw new InvalidDataException("A recipe has no ID.");
        }

        var id = json.Id;
        if (string.IsNullOrWhiteSpace(json.Machine))
        {
            throw new InvalidDataException($"Recipe {id} has no machine.");
        }

        if (json.Ticks is < 1)
        {
            throw new InvalidDataException($"Recipe {id} has {json.Ticks} ticks; it must be at least 1.");
        }

        if (json.Inputs is not { Count: > 0 })
        {
            throw new InvalidDataException($"Recipe {id} has no inputs.");
        }

        if (json.Outputs is not { Count: > 0 })
        {
            throw new InvalidDataException($"Recipe {id} has no outputs.");
        }

        var inputs = json.Inputs
            .Select(input => new ItemAmount(KnownItem(input.Item, id, items), CheckCount(input.Count, id)))
            .ToList();

        var outputs = json.Outputs
            .Select(output => new RecipeOutput(
                KnownItem(output.Item, id, items),
                CheckCount(output.Count, id),
                CheckChance(output.Chance ?? 1.0, id)))
            .ToList();

        return new Recipe(id, json.Machine, inputs, outputs, json.Ticks, json.Condition);
    }

    private static ItemId KnownItem(string? value, string recipeId, Dictionary<ItemId, Item> items)
    {
        var id = ParseItemId(value, $"recipe {recipeId}");
        return items.ContainsKey(id)
            ? id
            : throw new InvalidDataException($"Recipe {recipeId} uses {id}, which isn't in the item list.");
    }

    private static int CheckCount(int count, string recipeId) =>
        count >= 1
            ? count
            : throw new InvalidDataException($"Recipe {recipeId} has a count of {count}; it must be at least 1.");

    private static double CheckChance(double chance, string recipeId) =>
        chance > 0 && chance <= 1
            ? chance
            : throw new InvalidDataException($"Recipe {recipeId} has a chance of {chance}; it must be above 0 and at most 1.");

    private static ItemId ParseItemId(string? value, string where) =>
        ItemId.IsValid(value)
            ? new ItemId(value!)
            : throw new InvalidDataException($"'{value}' in {where} is not a namespaced item ID such as 'minecraft:iron_ingot'.");
}
