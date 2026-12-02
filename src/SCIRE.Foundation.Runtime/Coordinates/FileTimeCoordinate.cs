using SCIRE.Foundation.Abstractions.Context;
using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>A scoped point on a file timeline, composed of a file locator and a time offset.</summary>
public sealed class FileTimeCoordinate : CoordinateBase, ICoordinate<FileTimeTolerance>
{
    private readonly List<FrameShot> _shotLinks = [];
    private FileTimeTolerance? _tolerance;

    private FileTimeCoordinate() { }

    public Guid SchemaId { get; private set; }

    public FileCoordinate File { get; private set; } = null!;
    public TimeCoordinate Time { get; private set; } = null!;
    public FileTimeTolerance Tolerance =>
        _tolerance ??= new FileTimeTolerance(ExactTolerance.Instance, Time.Tolerance);

    public IReadOnlyCollection<FrameShot> ShotLinks => _shotLinks;

    public Guid? ShotId => _shotLinks.Count switch
    {
        0 => null,
        1 => _shotLinks[0].ShotId,
        _ => throw new InvalidOperationException("The point belongs to several shots. Use ShotLinks.")
    };

    public FileTimeCoordinate(Guid id, ContextBase context, Guid schemaId, FileCoordinate file, TimeCoordinate time)
        : base(id, context)
    {
        if (schemaId == Guid.Empty)
            throw new ArgumentException("A file-time point requires a schema ID.", nameof(schemaId));
        SchemaId = schemaId;
        File = file ?? throw new ArgumentNullException(nameof(file));
        Time = time ?? throw new ArgumentNullException(nameof(time));
    }

    public FileTimeCoordinate(Guid id, ContextBase context, Guid schemaId, FileCoordinate file, TimeSpan time)
        : this(id, context, schemaId, file, new TimeCoordinate(Guid.CreateVersion7(), time)) { }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeSpan time)
        : this(id, shot, new TimeCoordinate(Guid.CreateVersion7(), time)) { }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeCoordinate time)
        : this(id, (shot ?? throw new ArgumentNullException(nameof(shot))).Start.Context,
            shot.Start.SchemaId, shot.Start.File, time)
    {
        AddShot(shot);
    }

    public void AddShot(FileShot shot)
    {
        ArgumentNullException.ThrowIfNull(shot);

        if (!SharesTimelineWith(shot.Start))
            throw new ArgumentException("The frame and shot belong to different file timelines.", nameof(shot));

        if (_shotLinks.Any(link => link.ShotId == shot.Id))
            return;

        _shotLinks.Add(new FrameShot(Id, shot.Id));
    }

    internal bool SharesTimelineWith(FileTimeCoordinate other) =>
        ContextId == other.ContextId && SchemaId == other.SchemaId &&
        string.Equals(File.Path, other.File.Path, StringComparison.Ordinal);

    protected override CoordinateRelation? CompareValuesCore(
        CoordinateBase other, ICoordinateTolerance? tolerance)
    {
        if (tolerance is not (null or FileTimeTolerance))
            return null;

        var point = (FileTimeCoordinate)other;
        if (!SharesTimelineWith(point))
            return null;

        return Time.Matches(point.Time, ((FileTimeTolerance?)tolerance)?.Time)
            ? CoordinateRelation.Equal : CoordinateRelation.NotEqual;
    }
}
