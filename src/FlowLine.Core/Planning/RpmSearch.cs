namespace FlowLine.Core.Planning;

/// <summary>Finds the lowest whole RPM that reaches a target rate.</summary>
public static class RpmSearch
{
    public const int MaxRpm = 256;

    /// <summary>
    /// Returns the lowest whole RPM from <paramref name="minRpm"/> to <see cref="MaxRpm"/> whose
    /// rate meets <paramref name="target"/>, or <c>null</c> if even <see cref="MaxRpm"/> falls short.
    /// Checking every RPM is exact, works for rates that jump in steps, and takes microseconds.
    /// </summary>
    public static int? Lowest(Func<int, double> rate, double target, int minRpm = 0)
    {
        for (var rpm = minRpm; rpm <= MaxRpm; rpm++)
        {
            if (rate(rpm) >= target - Tolerance.Epsilon)
            {
                return rpm;
            }
        }

        return null;
    }
}
