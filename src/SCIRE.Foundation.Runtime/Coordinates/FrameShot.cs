namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>Associates a sampled point with one of its shots.</summary>
public sealed record FrameShot(Guid PointId, Guid ShotId);
