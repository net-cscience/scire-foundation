namespace SCIRE.Foundation.Abstractions.Coordinates;

/// <summary>An ordered pair of endpoint coordinates in one context.</summary>
public abstract class CoordinateRange<TCoordinate>
    where TCoordinate : ICoordinate
{
    public TCoordinate Start { get; }
    public TCoordinate End { get; }

    protected CoordinateRange(TCoordinate start, TCoordinate end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);

        if (start.ContextId == Guid.Empty)
            throw new ArgumentException("The start coordinate requires a context ID.", nameof(start));

        if (end.ContextId != start.ContextId)
            throw new ArgumentException("The endpoints belong to different contexts.", nameof(end));

        Start = start;
        End = end;
    }
}