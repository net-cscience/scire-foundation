using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>Two chronologically ordered points on one file timeline.</summary>
public sealed class FileTimeSpan : CoordinateRange<FileTimeCoordinate>
{
    /// <summary>
     /// Creates a new file time span.
    /// </summary>
    /// <param name="start"></param>
    /// <param name="end"></param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public FileTimeSpan(FileTimeCoordinate start, FileTimeCoordinate end)
        : base(start, end)
    {
        if (!start.SharesTimelineWith(end))
            throw new ArgumentException("The endpoints belong to different file timelines.", nameof(end));

        if (end.Time.Value < start.Time.Value)
            throw new ArgumentOutOfRangeException(nameof(end), "The end precedes the start.");
    }
}