using SCIRE.Foundation.Abstractions.Identity;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>A time offset with its observation uncertainty.</summary>
public sealed class TimeCoordinate : IIdentifiable
{
    private TimeCoordinate() { }

    public Guid Id { get; private set; }
    public TimeSpan Value { get; private set; }
    public TimeTolerance Tolerance { get; private set; } = TimeTolerance.Default;

    public TimeCoordinate(Guid id, TimeSpan value, TimeTolerance? tolerance = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A time axis requires an ID.", nameof(id));
        Id = id;
        Value = value;
        Tolerance = tolerance ?? TimeTolerance.Default;
    }

    internal bool Matches(TimeCoordinate other, TimeTolerance? tolerance)
    {
        var left = tolerance ?? Tolerance;
        var right = tolerance ?? other.Tolerance;
        var difference = Int128.Abs((Int128)Value.Ticks - other.Value.Ticks);
        return difference <= (Int128)left.Epsilon.Ticks + right.Epsilon.Ticks;
    }
}
