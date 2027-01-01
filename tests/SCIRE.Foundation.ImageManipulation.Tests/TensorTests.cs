using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class TensorTests
{
    [Theory]
    [InlineData(TensorLayout.Chw)]
    [InlineData(TensorLayout.Hwc)]
    public void WritesRowMajorRgbInRequestedLayoutAndPreservesTail(TensorLayout layout)
    {
        var image = Image<Rgb24>.CopyFrom(2, 2,
            [new(255, 0, 1), new(2, 3, 4), new(5, 6, 7), new(8, 9, 10)]);
        byte[] expected = layout == TensorLayout.Chw
            ? [255, 2, 5, 8, 0, 3, 6, 9, 1, 4, 7, 10]
            : [255, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        var values = new float[13];
        values[^1] = -1;
        image.CopyToTensor(values, layout);

        for (int i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i] / 255f, values[i]);
        Assert.Equal(-1f, values[^1]);
    }

    [Fact]
    public void AppliesChannelStatisticsAfterScalingToUnitRange()
    {
        var image = Image<Rgb24>.CopyFrom(2, 1, [new(255, 0, 255), new(0, 255, 0)]);
        var values = new float[6];
        image.CopyToTensor(values, TensorLayout.Chw, new Vector3(0.5f, 0.25f, 0.75f), new Vector3(0.5f, 0.25f, 1));
        Assert.Equal(new float[] { 1, -1, -1, 3, 0.25f, -0.75f }, values);
    }

    [Fact]
    public void RejectsInvalidTensorRequestsBeforeWriting()
    {
        var image = Image<Rgb24>.CopyFrom(1, 1, [new(20, 30, 40)]);
        float[] values = [-1, -2, -3];
        Assert.Throws<ArgumentException>(() => image.CopyToTensor(values.AsSpan(0, 2), TensorLayout.Hwc));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.CopyToTensor(values, (TensorLayout)42));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            image.CopyToTensor(values, TensorLayout.Hwc, new Vector3(0, float.NaN, 0), Vector3.One));
        foreach (float invalid in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                image.CopyToTensor(values, TensorLayout.Chw, Vector3.Zero, new Vector3(1, 1, invalid)));
        Assert.Equal(new float[] { -1, -2, -3 }, values);
    }

    [Fact]
    public void NormalizesActualClampedBoundsIncludingExclusiveEdges()
    {
        var regions = SpatialGrid.ClipSpatial.GetRegions(100, 60);
        Assert.Equal(new NormalizedRect(0, 0, 0.3, 0.4), regions[0].Bounds.Normalize(100, 60));
        Assert.Equal(new NormalizedRect(0.23, 0.3, 0.53, 0.7), regions[5].Bounds.Normalize(100, 60));
        Assert.Equal(new NormalizedRect(0.7, 0.6, 1, 1), regions[11].Bounds.Normalize(100, 60));
        Assert.Equal(new NormalizedRect(0, 0, 1, 1), new PixelRect(0, 0, 1, 1).Normalize(1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => regions[0].Bounds.Normalize(0, 60));
        Assert.Throws<ArgumentOutOfRangeException>(() => regions[11].Bounds.Normalize(99, 60));
    }
}
