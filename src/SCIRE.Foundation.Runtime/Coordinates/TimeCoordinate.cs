using SCIRE.Foundation.Abstractions.Context;
using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>A time offset with its observation uncertainty.</summary>
public sealed class TimeCoordinate : CoordinateBase, IContinuousCoordinate<TimeSpan, TimeTolerance>
{
    private TimeCoordinate() { }

    /// <summary>
    /// The time offset.
    /// </summary>
    public TimeSpan Value { get; private set; }

    /// <summary>
    /// The uncertainty on either side of the observed time.
    /// </summary>
    public TimeTolerance Tolerance { get; private set; } = TimeTolerance.Default;

    public TimeCoordinate(Guid id, ContextBase context, TimeSpan value, TimeTolerance? tolerance = null)
        : base(id, context)
    {
        Value = value;
        Tolerance = tolerance ?? TimeTolerance.Default;
    }

    protected override CoordinateRelation? CompareValuesCore(
        CoordinateBase other, ICoordinateTolerance? tolerance)
    {
        if (tolerance is not (null or TimeTolerance))
            return null;

        var time = (TimeCoordinate)other;
        var overrideTolerance = (TimeTolerance?)tolerance;
        var left = overrideTolerance ?? Tolerance;
        var right = overrideTolerance ?? time.Tolerance;

        var difference = Int128.Abs((Int128)Value.Ticks - time.Value.Ticks);
        var limit = (Int128)left.Epsilon.Ticks + right.Epsilon.Ticks;

        return difference <= limit ? CoordinateRelation.Equal : CoordinateRelation.NotEqual;
    }
}