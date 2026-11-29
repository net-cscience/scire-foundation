using SCIRE.Foundation.Abstractions.Context;
using SCIRE.Foundation.Abstractions.Coordinates;
using SCIRE.Foundation.Runtime.Sources;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>A registered file in one collection schema.</summary>
public sealed class FileCoordinate : CoordinateBase, IDiscreteCoordinate<Guid, ExactTolerance>
{
    private FileCoordinate() { }

    public Guid SchemaId { get; private set; }
    public Guid SourceId { get; private set; }

    public Guid Value => SourceId;
    public ExactTolerance Tolerance => ExactTolerance.Instance;

    public FileCoordinate(Guid id, ContextBase context, Guid schemaId, RegisteredFileSource source)
        : base(id, context)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (schemaId == Guid.Empty)
            throw new ArgumentException("A file coordinate requires a schema ID.", nameof(schemaId));

        if (source.ContextId != ContextId)
            throw new ArgumentException("The file belongs to another context.", nameof(source));

        SchemaId = schemaId;
        SourceId = source.Id;
    }

    protected override CoordinateRelation? CompareValuesCore(
        CoordinateBase other, ICoordinateTolerance? tolerance)
    {
        var file = (FileCoordinate)other;

        if (file.SchemaId != SchemaId || tolerance is not (null or ExactTolerance))
        {
            return null;
        }

        return SourceId == file.SourceId ? CoordinateRelation.Equal : CoordinateRelation.NotEqual;
    }
}