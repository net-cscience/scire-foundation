using SCIRE.Foundation.Abstractions.Context;
using SCIRE.Foundation.Abstractions.Coordinates;
using SCIRE.Foundation.Abstractions.Features;
using SCIRE.Foundation.Abstractions.Sources;
using SCIRE.Foundation.Runtime.Coordinates;

namespace SCIRE.Foundation.Runtime.Tests.Coordinates;

public sealed class FileTimelineTests
{
    private sealed class Owner() : ContextBase(Guid.NewGuid(), "test")
    {
        public override ISources AvailableSources => EmptySources.Instance;
        public override IEnumerable<IFeatureDescription> AvailableFeatures => [];
    }

    [Fact]
    public void ComparesLocatorAndPointScopeBeforeApplyingTimeTolerance()
    {
        var owner = new Owner();
        var schema = Guid.NewGuid();
        var point = Point(owner, schema, "./bin/video.mp4", 0);
        var edge = Point(owner, schema, "./bin/video.mp4", 10_000);
        Assert.NotEqual(point.File.Id, edge.File.Id);
        Assert.True(point.TryCompareValues(edge, null, out var relation));
        Assert.Equal(CoordinateRelation.Equal, relation);
        Assert.True(point.TryCompareValues(edge, FileTimeTolerance.Exact, out relation));
        Assert.Equal(CoordinateRelation.NotEqual, relation);
        Assert.True(point.TryCompareValues(Point(owner, schema, point.File.Path, 10_001), null, out relation));
        Assert.Equal(CoordinateRelation.NotEqual, relation);
        Assert.False(point.TryCompareValues(Point(owner, schema, "./bin/other.mp4", 0), null, out _));
        Assert.False(point.TryCompareValues(Point(owner, Guid.NewGuid(), point.File.Path, 0), null, out _));
        Assert.False(point.TryCompareValues(Point(new Owner(), schema, point.File.Path, 0), null, out _));
    }

    [Fact]
    public void KeepsOrderedEndpointsAndAllowsSeveralShotsPerSample()
    {
        var owner = new Owner();
        var schema = Guid.NewGuid();
        var start = Point(owner, schema, "video.mp4", 0);
        var end = Point(owner, schema, "video.mp4", 20);
        var span = new FileTimeSpan(start, end);
        var shot = new FileShot(Guid.NewGuid(), span);
        var frame = new FileTimeCoordinate(Guid.NewGuid(), shot, TimeSpan.FromTicks(10));
        Assert.Same(start, shot.Start);
        Assert.Same(end, shot.End);
        frame.AddShot(shot);
        Assert.Equal(shot.Id, frame.ShotId);
        frame.AddShot(new FileShot(Guid.NewGuid(), span));
        Assert.Equal(2, frame.ShotLinks.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileTimeSpan(end, start));
        var other = Point(owner, schema, "other.mp4", 20);
        Assert.Throws<ArgumentException>(() => new FileTimeSpan(start, other));
        Assert.Throws<ArgumentException>(() => other.AddShot(shot));
    }

    private static FileTimeCoordinate Point(ContextBase owner, Guid schema, string path, long ticks) =>
        new(Guid.NewGuid(), owner, schema, new FileCoordinate(Guid.NewGuid(), path), TimeSpan.FromTicks(ticks));
}
