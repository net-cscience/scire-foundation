namespace SCIRE.Foundation.Abstractions.Coordinates;

/// <summary>A value on a continuous axis.</summary>
public interface IContinuousCoordinate<out TValue, out TTolerance> : ICoordinate<TTolerance>
    where TTolerance : ICoordinateTolerance
{
    TValue Value { get; }
}