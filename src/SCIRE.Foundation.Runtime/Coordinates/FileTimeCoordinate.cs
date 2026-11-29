using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>A point composed of a file and an observed time offset.</summary>
public sealed class FileTimeCoordinate : CoordinateBase, ICoordinate<FileTimeTolerance>
{
    public FileCoordinate File { get; }
    public TimeCoordinate Time { get; }
    public FileTimeTolerance Tolerance { get; }
    public Guid? ShotId { get; }

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeCoordinate time, FileShot shot)
        : this(id, file, time)
    {
        ArgumentNullException.ThrowIfNull(shot);

        if (!SharesTimelineWith(shot.Bounds.Start))
            throw new ArgumentException("The frame and shot belong to different file timelines.", nameof(shot));

        ShotId = shot.Id;
    }

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeCoordinate time)
        : base(id, (file ?? throw new ArgumentNullException(nameof(file))).Context)
    {
        ArgumentNullException.ThrowIfNull(time);

        if (time.ContextId != ContextId)
            throw new ArgumentException("The two axes belong to different contexts.", nameof(time));

        File = file;
        Time = time;
        Tolerance = new FileTimeTolerance(file.Tolerance, time.Tolerance);
    }

    public FileTimeCoordinate(Guid id, FileCoordinate file, TimeSpan time)
        : this(id, file, new TimeCoordinate(
            Guid.CreateVersion7(),
            (file ?? throw new ArgumentNullException(nameof(file))).Context,
            time))
    {
    }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeCoordinate time)
        : this(id, (shot ?? throw new ArgumentNullException(nameof(shot))).Bounds.Start.File, time)
    {
        ShotId = shot.Id;
    }

    public FileTimeCoordinate(Guid id, FileShot shot, TimeSpan time)
        : this(id, (shot ?? throw new ArgumentNullException(nameof(shot))).Bounds.Start.File, time)
    {
        ShotId = shot.Id;
    }

    internal bool SharesTimelineWith(FileTimeCoordinate other, ExactTolerance? tolerance = null)
    {
        return File.TryCompareValues(other.File, tolerance, out var relation)
            && relation == CoordinateRelation.Equal;
    }

    protected override CoordinateRelation? CompareValuesCore(
        CoordinateBase other, ICoordinateTolerance? tolerance)
    {
        if (tolerance is not (null or FileTimeTolerance))
            return null;

        var point = (FileTimeCoordinate)other;
        var settings = (FileTimeTolerance?)tolerance;

        if (!SharesTimelineWith(point, settings?.File))
            return null;

        Time.TryCompareValues(point.Time, settings?.Time, out var relation);
        return relation;
    }
}