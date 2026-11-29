namespace SCIRE.Foundation.Abstractions.Coordinates;

public interface IDiscreteCoordinate<out TValue, out TTolerance>
    : ICoordinate<TTolerance>
    where TTolerance : ICoordinateTolerance
{
    TValue Value { get; }
}