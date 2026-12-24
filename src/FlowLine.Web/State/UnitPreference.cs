namespace FlowLine.Web.State;

/// <summary>The time unit the player wants rates shown in. Display only: it never changes the plan.</summary>
public sealed class UnitPreference
{
    /// <summary>Raised when the unit changes, so the page can redraw.</summary>
    public event Action? Changed;

    public RateUnit Unit { get; private set; } = RateUnit.Second;

    public void Set(RateUnit unit)
    {
        Unit = unit;
        Changed?.Invoke();
    }
}
