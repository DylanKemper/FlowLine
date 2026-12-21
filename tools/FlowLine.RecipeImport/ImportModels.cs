namespace FlowLine.RecipeImport;

/// <summary>
/// One file from Create's generated data folder.
/// <paramref name="Path"/> is relative to <c>src/generated/resources/data</c>,
/// such as <c>create/recipe/pressing/iron_ingot.json</c>.
/// </summary>
public sealed record SourceFile(string Path, string Json);

/// <summary>What the importer needs besides Create's files.</summary>
/// <param name="CreateVersion">Written to recipes.json, such as "6.0.10".</param>
/// <param name="Machines">Create recipe type to FlowLine machine ID, such as <c>create:pressing</c> → <c>mechanical-press</c>. Types not listed are skipped.</param>
/// <param name="TagItems">Ingredient tag to the one item FlowLine uses for it (tag-items.json).</param>
/// <param name="ItemNames">Item ID to display name (item-names.json).</param>
public sealed record ImportSettings(
    string CreateVersion,
    IReadOnlyDictionary<string, string> Machines,
    IReadOnlyDictionary<string, string> TagItems,
    IReadOnlyDictionary<string, string> ItemNames);

/// <summary>A recipe the importer left out on purpose, and why.</summary>
public sealed record SkippedRecipe(string Id, string Reason);

/// <summary>The new recipes.json text, plus what went in and what was left out.</summary>
public sealed record ImportResult(string Json, IReadOnlyList<string> ImportedIds, IReadOnlyList<SkippedRecipe> Skipped);
