namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>
/// TODO: Document this record.
/// </summary>
/// <param name="PointId"></param>
/// <param name="ShotId"></param>
/// <param name="SchemaId"></param>
/// <param name="SourceId"></param>
public sealed record FrameShot(Guid PointId, Guid ShotId, Guid SchemaId, Guid SourceId);