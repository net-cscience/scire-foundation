using SCIRE.Foundation.Abstractions.Identity;

namespace SCIRE.Foundation.Runtime.Coordinates;

public sealed class FileShot : IIdentifiable
{
    private FileTimeSpan? _bounds;

    private FileShot() { }

    public Guid Id { get; private set; }
    public Guid SchemaId { get; private set; }
    public Guid SourceId { get; private set; }
    public Guid StartId { get; private set; }
    public Guid EndId { get; private set; }

    public FileTimeCoordinate Start { get; private set; } = null!;
    public FileTimeCoordinate End { get; private set; } = null!;
    public FileTimeSpan Bounds => _bounds ??= new FileTimeSpan(Start, End);

    public FileShot(Guid id, FileTimeSpan bounds)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A shot requires an ID.", nameof(id));

        ArgumentNullException.ThrowIfNull(bounds);

        _bounds = bounds;
        Id = id;
        Start = bounds.Start;
        End = bounds.End;
        StartId = Start.Id;
        EndId = End.Id;
        SchemaId = Start.SchemaId;
        SourceId = Start.SourceId;
    }
}