using SCIRE.Foundation.Abstractions.Identity;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>An identified shot bounded by two points on a file timeline.</summary>
public sealed class FileShot : IIdentifiable
{
    public Guid Id { get; }
    public FileTimeSpan Bounds { get; }

    public FileShot(Guid id, FileTimeSpan bounds)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A shot requires an ID.", nameof(id));

        ArgumentNullException.ThrowIfNull(bounds);

        Id = id;
        Bounds = bounds;
    }
}