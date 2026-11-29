namespace SCIRE.Foundation.Abstractions.Coordinates;

/// <summary>An ordered pair of endpoint coordinates in one context.</summary>
public abstract class CoordinateRangeBase<TCoordinate> where TCoordinate : ICoordinate
{
    /// <summary>First endpoint.</summary>
    public TCoordinate Start { get; }

    /// <summary>Second endpoint.</summary>
    public TCoordinate End { get; }

    protected CoordinateRangeBase(TCoordinate start, TCoordinate end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);

        if (start.ContextId == Guid.Empty || start.ContextId != end.ContextId)
            throw new ArgumentException("Range endpoints must belong to the same identified context.");

        Start = start;
        End = end;
    }
}