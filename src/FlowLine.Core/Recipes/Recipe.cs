using FlowLine.Core.Items;

namespace FlowLine.Core.Recipes;

/// <summary>An item and how many of it one operation uses.</summary>
public sealed record ItemAmount(ItemId Item, int Count);

/// <summary>An item one operation makes, and how likely it is to appear (1 means always).</summary>
public sealed record RecipeOutput(ItemId Item, int Count, double Chance = 1.0)
{
    /// <summary>The average number made per operation (decision D5).</summary>
    public double ExpectedCount => Count * Chance;
}

/// <summary>One machine operation: what goes in and what comes out (decision D5).</summary>
/// <param name="Id">Create's recipe ID, such as <c>create:pressing/iron_ingot</c>.</param>
/// <param name="Machine">The machine's ID, such as <c>mechanical-press</c>.</param>
/// <param name="DurationTicks">The recipe's processing time, for machines whose speed depends on it.</param>
/// <param name="Condition">Something set up with blocks rather than settings, such as "heated" or "washing".</param>
public sealed record Recipe(
    string Id,
    string Machine,
    IReadOnlyList<ItemAmount> Inputs,
    IReadOnlyList<RecipeOutput> Outputs,
    int? DurationTicks = null,
    string? Condition = null);
