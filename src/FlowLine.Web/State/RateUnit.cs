using System.Globalization;

namespace FlowLine.Web.State;

/// <summary>The time unit rates are shown in. Core always works in items per second.</summary>
public enum RateUnit
{
    Second,
    Minute,
    Hour,
}

public static class RateUnitExtensions
{
    /// <summary>How many seconds are in the unit: multiply a per-second rate by this to show it.</summary>
    public static double Seconds(this RateUnit unit) => unit switch
    {
        RateUnit.Second => 1,
        RateUnit.Minute => 60,
        RateUnit.Hour => 3600,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>The word after "per", such as "minute".</summary>
    public static string Word(this RateUnit unit) => unit switch
    {
        RateUnit.Second => "second",
        RateUnit.Minute => "minute",
        RateUnit.Hour => "hour",
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>How much the rate's − and + buttons change it by, in this unit.</summary>
    public static double ButtonStep(this RateUnit unit) => unit switch
    {
        RateUnit.Second => 0.1,
        RateUnit.Minute => 5,
        RateUnit.Hour => 100,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>The smallest move of the rate slider, in this unit.</summary>
    public static double SliderStep(this RateUnit unit) => unit switch
    {
        RateUnit.Second => 0.01,
        RateUnit.Minute => 0.5,
        RateUnit.Hour => 30,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>The short form after a number, such as "/min".</summary>
    public static string Suffix(this RateUnit unit) => unit switch
    {
        RateUnit.Second => "/s",
        RateUnit.Minute => "/min",
        RateUnit.Hour => "/h",
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>A per-second rate shown in this unit with 2 decimal places, such as "60.00".</summary>
    public static string Show(this RateUnit unit, double perSecond) =>
        (perSecond * unit.Seconds()).ToString("0.00", CultureInfo.InvariantCulture);
}
