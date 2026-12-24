using FlowLine.Core.Items;
using FlowLine.Core.Recipes;

namespace FlowLine.Web.State;

/// <summary>How an item is drawn: its initials on a coloured square.</summary>
public sealed record ItemIcon(string Name, string Initials, string Background, string Ink);

/// <summary>
/// The one place that decides how items look. FlowLine draws its own squares; if the Create team
/// allows game sprites later, only this class and ItemSquare change.
/// </summary>
public sealed class ItemIcons(RecipeCatalog catalog)
{
    private const string DarkInk = "#1A1A1A";
    private const string LightInk = "#FFFFFF";
    private const string FallbackColour = "#9A9A9A";

    // FlowLine's own colours, picked to suggest each item. Items that aren't listed are grey.
    private static readonly Dictionary<string, string> Colours = new()
    {
        ["create:brass_ingot"] = "#D9A441",
        ["create:brass_sheet"] = "#D9A441",
        ["create:cardboard"] = "#C49A66",
        ["create:copper_sheet"] = "#E0905F",
        ["create:golden_sheet"] = "#F5D24A",
        ["create:iron_sheet"] = "#D8D8D8",
        ["create:pulp"] = "#B9A57A",
        ["minecraft:copper_ingot"] = "#E0905F",
        ["minecraft:dirt"] = "#86603A",
        ["minecraft:dirt_path"] = "#B8955A",
        ["minecraft:gold_ingot"] = "#F5D24A",
        ["minecraft:grass_block"] = "#6DAA3C",
        ["minecraft:iron_ingot"] = "#D8D8D8",
        ["minecraft:paper"] = "#EDEDE3",
        ["minecraft:sugar_cane"] = "#8FCB5A",
    };

    // The few squares too dark for dark initials.
    private static readonly HashSet<string> NeedsLightInk = ["minecraft:dirt"];

    public ItemIcon For(ItemId id)
    {
        var name = catalog.FindItem(id)?.Name;

        // Without a name, "create:not_added_yet" still gives the words "not added yet".
        var words = name ?? id.Value.Split(':')[1].Replace('_', ' ');
        var background = Colours.GetValueOrDefault(id.Value, FallbackColour);
        var ink = NeedsLightInk.Contains(id.Value) ? LightInk : DarkInk;

        return new ItemIcon(name ?? id.Value, InitialsOf(words), background, ink);
    }

    /// <summary>"Iron Ingot" gives "II", and a single word such as "Pulp" gives "Pu".</summary>
    private static string InitialsOf(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length > 1
            ? $"{words[0][0]}{words[1][0]}".ToUpperInvariant()
            : name[..Math.Min(2, name.Length)];
    }
}
