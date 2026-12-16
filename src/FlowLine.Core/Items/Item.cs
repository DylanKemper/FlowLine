namespace FlowLine.Core.Items;

/// <summary>An item and the name FlowLine shows for it, such as "Iron Sheet".</summary>
public sealed record Item(ItemId Id, string Name);
