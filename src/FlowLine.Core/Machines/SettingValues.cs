using System.Globalization;

using FlowLine.Core.Planning;

namespace FlowLine.Core.Machines;

/// <summary>
/// The values chosen for a machine's settings, stored as text so they come straight
/// from share links. <see cref="Resolve"/> checks them against the machine's settings
/// and fills in defaults; machines then read them with <see cref="Number"/> and <see cref="Choice"/>.
/// Numbers always use "." as the decimal point.
/// </summary>
public sealed class SettingValues
{
    private readonly Dictionary<string, string> values;

    public SettingValues(IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        this.values = new Dictionary<string, string>(values);
    }

    public static SettingValues Empty { get; } = new(new Dictionary<string, string>());

    public IReadOnlyDictionary<string, string> Values => values;

    public double Number(string key) =>
        values.TryGetValue(key, out var text) && TryParseNumber(text, out var number)
            ? number
            : throw new ArgumentException($"There's no number value for the setting '{key}'.", nameof(key));

    public string Choice(string key) =>
        values.TryGetValue(key, out var value)
            ? value
            : throw new ArgumentException($"There's no value for the setting '{key}'.", nameof(key));

    /// <summary>
    /// Checks these values against a machine's settings and returns a full set, with defaults
    /// for anything not given. Throws for unknown settings, values that aren't numbers or
    /// choices, numbers out of range, and numbers between steps.
    /// </summary>
    public SettingValues Resolve(IReadOnlyList<MachineSetting> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        foreach (var key in values.Keys)
        {
            if (!definitions.Any(d => d.Key == key))
            {
                throw new ArgumentException($"This machine has no setting called '{key}'.", nameof(definitions));
            }
        }

        var resolved = new Dictionary<string, string>();
        foreach (var definition in definitions)
        {
            var given = values.GetValueOrDefault(definition.Key);
            resolved[definition.Key] = definition switch
            {
                NumberSetting number => ResolveNumber(number, given),
                ChoiceSetting choice => ResolveChoice(choice, given),
                _ => throw new NotSupportedException($"Unknown kind of setting: {definition.GetType().Name}."),
            };
        }

        return new SettingValues(resolved);
    }

    private static string ResolveNumber(NumberSetting setting, string? given)
    {
        if (given is null)
        {
            return setting.Default.ToString(CultureInfo.InvariantCulture);
        }

        if (!TryParseNumber(given, out var number))
        {
            throw new ArgumentException($"The setting '{setting.Key}' needs a number, not '{given}'.", nameof(given));
        }

        if (number < setting.Min - Tolerance.Epsilon || number > setting.Max + Tolerance.Epsilon)
        {
            throw new ArgumentOutOfRangeException(nameof(given), number,
                $"The setting '{setting.Key}' must be from {setting.Min} to {setting.Max}.");
        }

        var steps = (number - setting.Min) / setting.Step;
        if (Math.Abs(steps - Math.Round(steps)) > Tolerance.Epsilon)
        {
            throw new ArgumentException(
                $"The setting '{setting.Key}' goes up in steps of {setting.Step} from {setting.Min}, so {given} isn't allowed.",
                nameof(given));
        }

        return number.ToString(CultureInfo.InvariantCulture);
    }

    private static string ResolveChoice(ChoiceSetting setting, string? given)
    {
        if (given is null)
        {
            return setting.Default;
        }

        return setting.Choices.Any(c => c.Value == given)
            ? given
            : throw new ArgumentException($"'{given}' isn't one of the choices for the setting '{setting.Key}'.", nameof(given));
    }

    private static bool TryParseNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && double.IsFinite(number);
}
