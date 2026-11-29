namespace SCIRE.Foundation.Abstractions.Coordinates;

/// <summary>Requires exact equality on an axis.</summary>
public sealed class ExactTolerance : ICoordinateTolerance
{
    public static ExactTolerance Instance { get; } = new();

    private ExactTolerance()
    {
    }
}