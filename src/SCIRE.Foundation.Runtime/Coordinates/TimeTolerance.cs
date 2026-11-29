using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>Uncertainty on either side of one observed time.</summary>
public sealed record TimeTolerance : ICoordinateTolerance
{
    /// <summary>Half a millisecond per observation.</summary>
    public static TimeTolerance Default { get; } =
        new(TimeSpan.FromTicks(TimeSpan.TicksPerMillisecond / 2));

    public static TimeTolerance Exact { get; } = new(TimeSpan.Zero);

    public TimeSpan Epsilon { get; }

    public TimeTolerance(TimeSpan epsilon)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(epsilon, TimeSpan.Zero);
        Epsilon = epsilon;
    }
}