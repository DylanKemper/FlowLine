using System.Text.Json.Serialization;

namespace FlowLine.Core.Recipes;

// The shape of recipes.json. Everything is nullable so that missing values reach
// RecipeCatalog's checks and get a clear message, instead of failing inside the JSON reader.

internal sealed class RecipeFileJson
{
    public string? CreateVersion { get; init; }
    public List<ItemJson>? Items { get; init; }
    public List<RecipeJson>? Recipes { get; init; }
}

internal sealed class ItemJson
{
    public string? Id { get; init; }
    public string? Name { get; init; }
}

internal sealed class RecipeJson
{
    public string? Id { get; init; }
    public string? Machine { get; init; }
    public int? Ticks { get; init; }
    public string? Condition { get; init; }
    public List<AmountJson>? Inputs { get; init; }
    public List<OutputJson>? Outputs { get; init; }
}

internal sealed class AmountJson
{
    public string? Item { get; init; }
    public int Count { get; init; }
}

internal sealed class OutputJson
{
    public string? Item { get; init; }
    public int Count { get; init; }
    public double? Chance { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RecipeFileJson))]
internal sealed partial class RecipeJsonContext : JsonSerializerContext
{
}
