namespace FlowLine.Core.Machines;

/// <summary>The machines FlowLine knows about, in the order they're listed in the UI.</summary>
public sealed class MachineCatalog
{
    private readonly Dictionary<string, IMachine> byId = [];

    /// <summary>The machines built into FlowLine.</summary>
    public MachineCatalog()
        : this([new MechanicalPress()])
    {
    }

    public MachineCatalog(IEnumerable<IMachine> machines)
    {
        ArgumentNullException.ThrowIfNull(machines);

        All = [.. machines];
        foreach (var machine in All)
        {
            if (!byId.TryAdd(machine.Id, machine))
            {
                throw new ArgumentException($"Two machines have the ID '{machine.Id}'.", nameof(machines));
            }
        }
    }

    public IReadOnlyList<IMachine> All { get; }

    public IMachine? Find(string id) => byId.GetValueOrDefault(id);
}
