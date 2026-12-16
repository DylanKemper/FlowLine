namespace FlowLine.Core.Items;

/// <summary>A namespaced item ID such as <c>minecraft:iron_ingot</c> or <c>create:iron_sheet</c> (decision A5).</summary>
public readonly record struct ItemId
{
    public ItemId(string value)
    {
        if (!IsValid(value))
        {
            throw new ArgumentException(
                $"'{value}' is not a namespaced item ID such as 'minecraft:iron_ingot'.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>True when <paramref name="value"/> is exactly one namespace and one path, separated by a colon.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split(':');
        return parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0;
    }

    public override string ToString() => Value;
}
