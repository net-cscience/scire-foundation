namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class TransformTests
{
    private static Image<Gray8> Frame() => Image<Gray8>.FromBytes(3, 2, [1, 2, 3, 4, 5, 6]);

    [Fact]
    public void RotateAndFlipPermuteNonSquareImagesExactly()
    {
        var image = Frame();
        var clockwise = image.Rotate(QuarterTurn.Clockwise90);
        Assert.Equal((2, 3), (clockwise.Width, clockwise.Height));
        Assert.Equal(new byte[] { 4, 1, 5, 2, 6, 3 }, clockwise.PixelBytes.ToArray());
        Assert.Equal(new byte[] { 3, 6, 2, 5, 1, 4 }, image.Rotate(QuarterTurn.CounterClockwise90).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 6, 5, 4, 3, 2, 1 }, image.Rotate(QuarterTurn.Half).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 3, 2, 1, 6, 5, 4 }, image.Flip(FlipAxis.Horizontal).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 4, 5, 6, 1, 2, 3 }, image.Flip(FlipAxis.Vertical).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, image.PixelBytes.ToArray());
    }

    [Fact]
    public void CropAndMasksOperateOnTheSameHalfOpenRectangle()
    {
        var image = Frame();
        var region = new PixelRect(1, 0, 2, 1);
        Assert.Equal(new byte[] { 2, 3 }, image.Crop(region).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 0, 2, 3, 0, 0, 0 }, image.KeepOnly(region).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 1, 9, 9, 4, 5, 6 }, image.MaskOut(region, new Gray8(9)).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 2, 3, 3, 2, 3, 3 }, image.Extract(region, Resampler.Nearest).PixelBytes.ToArray());
    }

    [Fact]
    public void ResizingRoundsDimensionsHalfUpAndKeepsAtLeastOnePixel()
    {
        var image = Frame();
        var fitted = image.Resize(new Fit(8, 1));
        Assert.Equal((2, 1), (fitted.Width, fitted.Height));
        var unchanged = image.Resize(new Fit(5, 5));
        Assert.Equal((3, 2), (unchanged.Width, unchanged.Height));
        var scaled = image.Resize(new FixedWidth(6));
        Assert.Equal((6, 4), (scaled.Width, scaled.Height));
        var narrow = image.Crop(new PixelRect(0, 0, 3, 1)).Resize(new FixedWidth(1));
        Assert.Equal((1, 1), (narrow.Width, narrow.Height));
    }

    [Fact]
    public void PadUsesTheRequestedColorOnTheBottomOrRightForAnOddRemainder()
    {
        var image = Frame();
        var right = image.Resize(new Pad(4, 2), fill: new Gray8(9));
        Assert.Equal(new byte[] { 1, 2, 3, 9, 4, 5, 6, 9 }, right.PixelBytes.ToArray());
        var bottom = image.Resize(new Pad(6, 5), Resampler.Nearest, new Gray8(9));
        Assert.Equal(new Gray8(1), bottom.GetRow(0)[0]);
        Assert.Equal(new Gray8(6), bottom.GetRow(3)[5]);
        Assert.Equal(new Gray8(9), bottom.GetRow(4)[5]);
    }

    [Fact]
    public void BilinearUsesUnroundedCoverageAndDiscardsHiddenColors()
    {
        var image = Image<Rgba32>.CopyFrom(2, 2,
        [
            new Rgba32(255, 0, 0, 255), new Rgba32(0, 255, 0, 0),
            new Rgba32(0, 255, 0, 0), new Rgba32(0, 0, 255, 85)
        ]);
        var center = image.Resize(new Stretch(1, 1));
        Assert.Equal(new Rgba32(191, 0, 64, 85), center.Pixels[0]);
        var edge = image.Crop(new PixelRect(0, 0, 2, 1)).Resize(new Stretch(3, 1));
        Assert.Equal(new Rgba32(255, 0, 0, 128), edge.Pixels[1]);
        Assert.Equal(default(Rgba32), edge.Pixels[2]);
        Assert.Equal(new Rgba32(0, 255, 0, 0), image.Pixels[1]);
    }

    [Fact]
    public void RejectsEmptyRequestsInvalidDimensionsAndUnknownModesEvenOnNoOps()
    {
        var image = Frame();
        Assert.ThrowsAny<ArgumentException>(() => image.Resize(default(ResizeTarget)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(new FixedWidth(0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(new Fit(1, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(new Pad(0, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(new Stretch(int.MaxValue, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(new Stretch(3, 2), (Resampler)42));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Flip((FlipAxis)42));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Rotate((QuarterTurn)42));
    }
}
