using SCIRE.Foundation.Abstractions.Coordinates;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>The tolerances of a file-time point's two axes.</summary>
public sealed record FileTimeTolerance : ICoordinateTolerance
{
    public static FileTimeTolerance Default { get; } =
        new(ExactTolerance.Instance, TimeTolerance.Default);

    public static FileTimeTolerance Exact { get; } =
        new(ExactTolerance.Instance, TimeTolerance.Exact);

    public ExactTolerance File { get; }
    public TimeTolerance Time { get; }

    public TimeSpan Epsilon => Time.Epsilon;

    public FileTimeTolerance(ExactTolerance file, TimeTolerance time)
    {
        File = file ?? throw new ArgumentNullException(nameof(file));
        Time = time ?? throw new ArgumentNullException(nameof(time));
    }

    public FileTimeTolerance(TimeSpan epsilon)
        : this(ExactTolerance.Instance, new TimeTolerance(epsilon))
    {
    }
}