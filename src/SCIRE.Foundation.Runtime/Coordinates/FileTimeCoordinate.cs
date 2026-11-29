using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

public sealed class FileTimeCoordinate : CoordinateBase, ICoordinate<FileTimeTolerance>
{
    private readonly List<FrameShot> _shotLinks = [];
    private FileTimeTolerance? _tolerance;

    private FileTimeCoordinate() { }

    public Guid FileId { get; private set; }
    public Guid TimeId { get; private set; }
    public Guid SchemaId { get; private set; }
    public Guid SourceId { get; private set; }

    public FileCoordinate File { get; private set; } = null!;
    public TimeCoordinate Time { get; private set; } = null!;
    public FileTimeTolerance Tolerance =>
        _tolerance ??= new FileTimeTolerance(File.Tolerance, Time.Tolerance);

    public IReadOnlyCollection<FrameShot> ShotLinks => _shotLinks;

    public Guid? ShotId => _shotLinks.Count switch
    {
        0 => null,
        1 => _shotLinks[0].ShotId,
        _ => throw new InvalidOperationException("The point belongs to several shots. Use ShotLinks.")
    };

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeCoordinate time)
        : base(id, (file ?? throw new ArgumentNullException(nameof(file))).Context)
    {
        ArgumentNullException.ThrowIfNull(time);

        if (time.ContextId != ContextId)
            throw new ArgumentException("The axes belong to different contexts.", nameof(time));

        File = file;
        Time = time;
        FileId = file.Id;
        TimeId = time.Id;
        SchemaId = file.SchemaId;
        SourceId = file.SourceId;
    }

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeSpan time)
        : this(id, file, new TimeCoordinate(
            Guid.CreateVersion7(),
            (file ?? throw new ArgumentNullException(nameof(file))).Context,
            time))
    {
    }

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeCoordinate time, FileShot shot)
        : this(id, file, time)
    {
        AddShot(shot);
    }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeCoordinate time)
        : this(id, (shot ?? throw new ArgumentNullException(nameof(shot))).Start.File, time, shot)
    {
    }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeSpan time)
        : this(id, (shot ?? throw new ArgumentNullException(nameof(shot))).Start.File, time)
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

        _shotLinks.Add(new FrameShot(Id, shot.Id, SchemaId, SourceId));
    }

    internal bool SharesTimelineWith(FileTimeCoordinate other) =>
        ContextId == other.ContextId && SchemaId == other.SchemaId && SourceId == other.SourceId;

    protected override CoordinateRelation? CompareValuesCore(
        CoordinateBase other, ICoordinateTolerance? tolerance)
    {
        if (tolerance is not (null or FileTimeTolerance))
            return null;

        var point = (FileTimeCoordinate)other;
        if (!SharesTimelineWith(point))
            return null;

        Time.TryCompareValues(point.Time, ((FileTimeTolerance?)tolerance)?.Time, out var relation);
        return relation;
    }
}