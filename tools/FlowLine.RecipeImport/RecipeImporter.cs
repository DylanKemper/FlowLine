using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using FlowLine.Core.Items;

namespace FlowLine.RecipeImport;

/// <summary>
/// Turns Create's generated recipe files into FlowLine's recipes.json (decision D9).
/// Recipes FlowLine can't use yet are skipped and reported. Gaps in the hand-written
/// lists (an unmapped tag, an item with no name) stop the import, so nothing is silently dropped.
/// </summary>
public static class RecipeImporter
{
    private static readonly JsonSerializerOptions OutputOptions = new()
    {
        WriteIndented = true,
        IndentSize = 2,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static ImportResult Import(IEnumerable<SourceFile> files, ImportSettings settings)
    {
        var recipes = new List<ImportedRecipe>();
        var skipped = new List<SkippedRecipe>();

        foreach (var file in files)
        {
            if (RecipeIdFromPath(file.Path) is not { } id)
            {
                continue;
            }

            var root = Parse(file.Json, id);
            if (SkipReason(root, settings) is { } reason)
            {
                skipped.Add(new SkippedRecipe(id, reason));
                continue;
            }

            recipes.Add(Convert(id, root, settings));
        }

        recipes.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        skipped.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        var json = Write(recipes, settings);
        return new ImportResult(json, [.. recipes.Select(r => r.Id)], skipped);
    }

    /// <summary><c>create/recipe/pressing/iron_ingot.json</c> → <c>create:pressing/iron_ingot</c>; null for files that aren't recipes.</summary>
    private static string? RecipeIdFromPath(string path)
    {
        var parts = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3 || parts[1] != "recipe" || !parts[^1].EndsWith(".json", StringComparison.Ordinal))
        {
            return null;
        }

        var name = string.Join('/', parts[2..]);
        return $"{parts[0]}:{name[..^".json".Length]}";
    }

    private static JsonObject Parse(string json, string id)
    {
        try
        {
            return JsonNode.Parse(json) as JsonObject
                ?? throw new InvalidDataException($"Recipe {id} isn't a JSON object.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Recipe {id} isn't valid JSON: {ex.Message}", ex);
        }
    }

    /// <summary>The mods present in plain Create, which is all FlowLine covers (decision D5).</summary>
    private static readonly HashSet<string> BaseMods = ["minecraft", "neoforge", "create"];

    private static string? SkipReason(JsonObject root, ImportSettings settings)
    {
        if (ConditionSkipReason(root["neoforge:conditions"]) is { } conditionReason)
        {
            return conditionReason;
        }

        var type = root["type"]?.GetValue<string>();
        if (type is null || !settings.Machines.ContainsKey(type))
        {
            return $"recipe type {type ?? "(none)"} has no FlowLine machine yet";
        }

        var entries = Objects(root["ingredients"]).Concat(Objects(root["results"]));
        if (entries.Any(IsFluid))
        {
            return "uses fluids, which FlowLine doesn't support yet";
        }

        return null;
    }

    /// <summary>
    /// Works the recipe's conditions out as if only Minecraft, NeoForge and Create are installed.
    /// Returns why the recipe should be skipped, or null to keep it.
    /// </summary>
    private static string? ConditionSkipReason(JsonNode? conditions)
    {
        if (conditions is not JsonArray list)
        {
            return null;
        }

        foreach (var condition in list)
        {
            var (met, unknownType) = Evaluate(condition);
            if (unknownType is not null)
            {
                return $"has a condition FlowLine can't check ({unknownType})";
            }

            if (met is false)
            {
                return "only applies when other mods are installed; FlowLine covers base Create only";
            }
        }

        return null;
    }

    /// <summary>Met is true or false; if the condition can't be checked, Met is null and UnknownType names it.</summary>
    private static (bool? Met, string? UnknownType) Evaluate(JsonNode? node)
    {
        var condition = node as JsonObject;
        var type = condition?["type"]?.GetValue<string>();

        switch (type)
        {
            case "neoforge:true":
                return (true, null);
            case "neoforge:false":
                return (false, null);
            case "neoforge:mod_loaded":
                return (BaseMods.Contains(condition!["modid"]?.GetValue<string>() ?? ""), null);
            case "neoforge:not":
                var inner = Evaluate(condition!["value"]);
                return inner.Met is { } met ? (!met, null) : inner;
            case "neoforge:and":
            case "neoforge:or":
                var results = new List<bool>();
                foreach (var value in condition!["values"] as JsonArray ?? [])
                {
                    var result = Evaluate(value);
                    if (result.Met is not { } valueMet)
                    {
                        return result;
                    }

                    results.Add(valueMet);
                }

                return (type == "neoforge:and" ? results.All(r => r) : results.Any(r => r), null);
            default:
                return (null, type ?? "a condition with no type");
        }
    }

    private static ImportedRecipe Convert(string id, JsonObject root, ImportSettings settings)
    {
        var machine = settings.Machines[root["type"]!.GetValue<string>()];

        if (root["ingredients"] is not JsonArray { Count: > 0 } ingredients)
        {
            throw new InvalidDataException($"Recipe {id} has no ingredients.");
        }

        // The same ingredient listed more than once is combined into one count, keeping first-seen order.
        var inputs = new List<(string Item, int Count)>();
        foreach (var ingredient in ingredients)
        {
            var item = IngredientItem(ingredient, id, settings);
            var count = (ingredient as JsonObject)?["count"]?.GetValue<int>() ?? 1;
            var index = inputs.FindIndex(i => i.Item == item);
            if (index >= 0)
            {
                inputs[index] = (item, inputs[index].Count + count);
            }
            else
            {
                inputs.Add((item, count));
            }
        }

        // Results stay as listed: the same item can appear once always and again with a chance.
        var outputs = Elements(root["results"], id, "results")
            .Select(result => (
                Item: CheckItemId(result["id"]?.GetValue<string>(), id),
                Count: result["count"]?.GetValue<int>() ?? 1,
                Chance: result["chance"]?.GetValue<double>() ?? 1.0))
            .ToList();

        var ticks = root["processing_time"]?.GetValue<int>();
        var heat = root["heat_requirement"]?.GetValue<string>();
        var condition = heat is null or "none" ? null : heat;

        return new ImportedRecipe(id, machine, ticks, condition, inputs, outputs);
    }

    private static string IngredientItem(JsonNode? node, string id, ImportSettings settings)
    {
        // A list means "any one of these". Like a tag, it needs one item to stand for it: the first listed.
        if (node is JsonArray choices)
        {
            return choices.Count > 0
                ? IngredientItem(choices[0], id, settings)
                : throw new InvalidDataException($"Recipe {id} has an empty list of ingredient choices.");
        }

        if (node is not JsonObject ingredient)
        {
            throw new InvalidDataException(
                $"Recipe {id} has an ingredient FlowLine can't read: {node?.ToJsonString()}");
        }

        if (ingredient["item"]?.GetValue<string>() is { } item)
        {
            return CheckItemId(item, id);
        }

        if (ingredient["tag"]?.GetValue<string>() is { } tag)
        {
            return settings.TagItems.TryGetValue(tag, out var tagItem)
                ? CheckItemId(tagItem, id)
                : throw new InvalidDataException(
                    $"Recipe {id} uses the tag {tag}, which tag-items.json doesn't map to an item.");
        }

        throw new InvalidDataException(
            $"Recipe {id} has an ingredient FlowLine can't read: {ingredient.ToJsonString()}");
    }

    private static string CheckItemId(string? item, string id) =>
        ItemId.IsValid(item)
            ? item!
            : throw new InvalidDataException($"Recipe {id} has '{item}', which isn't a namespaced item ID.");

    private static bool IsFluid(JsonObject entry) =>
        entry.ContainsKey("amount")
        || entry.ContainsKey("fluid")
        || entry.ContainsKey("fluid_tag")
        || (entry["type"]?.GetValue<string>()?.Contains("fluid", StringComparison.OrdinalIgnoreCase) ?? false);

    private static IEnumerable<JsonObject> Objects(JsonNode? node) =>
        node is JsonArray array ? array.OfType<JsonObject>() : [];

    private static List<JsonObject> Elements(JsonNode? node, string id, string field)
    {
        if (node is not JsonArray array || array.Count == 0)
        {
            throw new InvalidDataException($"Recipe {id} has no {field}.");
        }

        return [.. array.Select(element => element as JsonObject
            ?? throw new InvalidDataException($"Recipe {id} has an entry in {field} FlowLine can't read: {element?.ToJsonString()}"))];
    }

    private static string Write(List<ImportedRecipe> recipes, ImportSettings settings)
    {
        var usedItems = recipes
            .SelectMany(r => r.Inputs.Select(i => (i.Item, r.Id)).Concat(r.Outputs.Select(o => (o.Item, r.Id))))
            .GroupBy(x => x.Item)
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        var items = new JsonArray();
        foreach (var group in usedItems)
        {
            if (!settings.ItemNames.TryGetValue(group.Key, out var name) || string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidDataException(
                    $"Item {group.Key} (used by {group.First().Id}) has no name in item-names.json.");
            }

            items.Add(new JsonObject { ["id"] = group.Key, ["name"] = name });
        }

        var recipeArray = new JsonArray();
        foreach (var recipe in recipes)
        {
            var json = new JsonObject { ["id"] = recipe.Id, ["machine"] = recipe.Machine };
            if (recipe.Ticks is { } ticks)
            {
                json["ticks"] = ticks;
            }

            if (recipe.Condition is { } condition)
            {
                json["condition"] = condition;
            }

            json["inputs"] = new JsonArray([.. recipe.Inputs.Select(i =>
                (JsonNode)new JsonObject { ["item"] = i.Item, ["count"] = i.Count })]);

            json["outputs"] = new JsonArray([.. recipe.Outputs.Select(o =>
            {
                var output = new JsonObject { ["item"] = o.Item, ["count"] = o.Count };
                if (o.Chance != 1.0)
                {
                    output["chance"] = o.Chance;
                }

                return (JsonNode)output;
            })]);

            recipeArray.Add(json);
        }

        var root = new JsonObject
        {
            ["createVersion"] = settings.CreateVersion,
            ["items"] = items,
            ["recipes"] = recipeArray,
        };

        return root.ToJsonString(OutputOptions) + "\n";
    }

    private sealed record ImportedRecipe(
        string Id,
        string Machine,
        int? Ticks,
        string? Condition,
        List<(string Item, int Count)> Inputs,
        List<(string Item, int Count, double Chance)> Outputs);
}
