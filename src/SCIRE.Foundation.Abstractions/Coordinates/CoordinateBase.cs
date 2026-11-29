using SCIRE.Foundation.Abstractions.Context;

namespace SCIRE.Foundation.Abstractions.Coordinates;

public abstract class CoordinateBase : ICoordinate
{
    /// <summary>
    /// Creates an empty Coordinate for persistence materialization.
    /// </summary>
    protected CoordinateBase()
    {
    }

    /// <summary>
    /// Creates a Coordinate belonging to the provided Context.
    /// </summary>
    /// <param name="id">Stable identity used to reference the Coordinate.</param>
    /// <param name="context">Context whose universe gives this Coordinate its meaning.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="id"/> is empty or the Context has no stable identity.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="context"/> is <see langword="null"/>.
    /// </exception>
    protected CoordinateBase(Guid id, ContextBase context)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("The coordinate ID must not be empty.", nameof(id));

        ArgumentNullException.ThrowIfNull(context);

        if (context.Id == Guid.Empty)
            throw new ArgumentException("The context must be persisted before creating the coordinate.", nameof(context));

        this.Id = id;
        this.ContextId = context.Id;
        this.Context = context;
    }

    /// <inheritdoc />
    public Guid Id { get; protected set; }

    /// <inheritdoc />
    public Guid ContextId { get; protected set; }

    /// <summary>
    /// Gets or sets the Context containing this Coordinate.
    /// </summary>
    public ContextBase Context { get; protected set; } = null!;

    /// <inheritdoc />
    IContext ICoordinate.Context => this.Context;

    public bool TryCompareValues(
        ICoordinate other,
        ICoordinateTolerance? tolerance,
        out CoordinateRelation? relation)
    {
        relation = null;

        if (other is not CoordinateBase point || point.GetType() != GetType() || point.ContextId != ContextId)
        {
            return false;
        }

        relation = CompareValuesCore(point, tolerance);
        return relation.HasValue;
    }

    protected abstract CoordinateRelation? CompareValuesCore(
        CoordinateBase other,
        ICoordinateTolerance? tolerance);

    /// <summary>
    /// Binds the Coordinate to the specified Context.
    /// </summary>
    /// <param name="context">The Context to bind the Coordinate to.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="context"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the Context is not the same as the one associated with this Coordinate.
    /// </exception>
    public void BindContext(ContextBase context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Id != ContextId)
            throw new ArgumentException("The coordinate belongs to another context.", nameof(context));

        Context = context;
    }
}