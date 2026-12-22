namespace FlowLine.Core.Machines;

/// <summary>
/// An extra setting a machine declares (decision A3). There are only two kinds,
/// so the UI only needs two kinds of control.
/// </summary>
public abstract record MachineSetting(string Key, string Label);

/// <summary>A number from <paramref name="Min"/> to <paramref name="Max"/> in steps of <paramref name="Step"/>, such as a stack size.</summary>
public sealed record NumberSetting(string Key, string Label, string Unit,
    double Min, double Max, double Step, double Default) : MachineSetting(Key, Label);

/// <summary>One of a list of choices, such as working on a belt or a depot.</summary>
public sealed record ChoiceSetting(string Key, string Label,
    IReadOnlyList<SettingChoice> Choices, string Default) : MachineSetting(Key, Label);

public sealed record SettingChoice(string Value, string Label);
