namespace FlowLine.RecipeImport;

/// <summary>
/// Which Create recipe types become which FlowLine machine. A type is added here
/// when its machine is added to Core; every other type is skipped.
/// </summary>
public static class RecipeTypes
{
    public static IReadOnlyDictionary<string, string> Machines { get; } = new Dictionary<string, string>
    {
        ["create:pressing"] = "mechanical-press",
    };
}
