namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class FilterTests
{
    [Fact]
    public void AdjustmentsPreserveTheSourceAndOnlyOpacityChangesAlpha()
    {
        var color = new Rgba32(200, 100, 50, 128);
        var image = Image<Rgba32>.CopyFrom(1, 1, [color]);
        Assert.Equal(new Rgba32(255, 200, 100, 128), image.Brightness(2).Pixels[0]);
        Assert.Equal(new Rgba32(128, 128, 128, 128), image.Contrast(0).Pixels[0]);
        Assert.Equal(new Rgba32(55, 155, 205, 128), image.Invert().Pixels[0]);
        Assert.Equal(new Rgba32(200, 100, 50, 32), image.Opacity(0.25f).Pixels[0]);
        Assert.Equal(color, image.Pixels[0]);
    }

    [Fact]
    public void GrayscaleAndThresholdUseBt601AndIncludeTheThreshold()
    {
        var image = Image<Rgba32>.CopyFrom(2, 1, [new(255, 0, 0, 1), new(0, 255, 0, 127)]);
        Assert.Equal(new Rgba32(76, 76, 76, 1), image.Grayscale().Pixels[0]);
        Assert.Equal(new Rgba32(150, 150, 150, 127), image.Saturate(0).Pixels[1]);
        var mask = image.BinaryThreshold(0.587f);
        Assert.Equal(new Rgba32(0, 0, 0, 1), mask.Pixels[0]);
        Assert.Equal(new Rgba32(255, 255, 255, 127), mask.Pixels[1]);
    }

    [Fact]
    public void FiltersPreserveSixteenBitPrecisionAndExtendedFloatValues()
    {
        var image = Image<Rgba64>.CopyFrom(1, 1, [new(1001, 2002, 3003, 12345)]);
        Assert.Equal(new Rgba64(2002, 4004, 6006, 12345), image.Brightness(2).Pixels[0]);
        var hdr = Image<RgbaVector>.CopyFrom(1, 1, [new(1.5f, -0.25f, 0.75f, 0.5f)]);
        Assert.Equal(new RgbaVector(2.5f, -1, 1, 0.5f), hdr.Contrast(2).Pixels[0]);
    }

    [Fact]
    public void PixelationSamplesTheCenterOfEachClippedBlock()
    {
        var image = Image<Gray8>.FromBytes(4, 3, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);
        Assert.Equal(new byte[] { 6, 6, 6, 8, 6, 6, 6, 8, 6, 6, 6, 8 }, image.Pixelate(3).PixelBytes.ToArray());
        Assert.Equal(new byte[] { 6, 6, 8, 8, 6, 6, 8, 8, 10, 10, 12, 12 }, image.Pixelate(2).PixelBytes.ToArray());
        Assert.All(image.Pixelate(int.MaxValue).Pixels.ToArray(), p => Assert.Equal(new Gray8(7), p));
    }

    [Fact]
    public void DrawImageClipsNegativeOriginsAndUsesStraightAlphaWithGlobalOpacity()
    {
        var blue = new RgbaVector(0, 0, 1, 0.5f);
        var background = Image<RgbaVector>.CopyFrom(2, 2, [blue, blue, blue, blue]);
        var overlay = Image<RgbaVector>.CopyFrom(2, 2, [default, new(2, 0, 0, 0.5f), default, default]);
        var drawn = background.DrawImage(overlay, -1, 1, 0.5f);
        Assert.Equal(new RgbaVector(0.8f, 0, 0.6f, 0.625f), drawn.GetRow(1)[0]);
        Assert.Equal(blue, drawn.GetRow(1)[1]);
        Assert.Equal(blue, background.GetRow(1)[0]);
        Assert.Equal(blue, background.DrawImage(overlay, int.MinValue, int.MaxValue).Pixels[0]);
    }

    [Fact]
    public void TransparentOverlaysRetainHiddenColorsAndOpaquePixelsCopyExactly()
    {
        var hidden = new Rgba64(1, 2, 3, 0);
        var color = new Rgba64(41, 1027, 65003, 65535);
        var image = Image<Rgba64>.CopyFrom(2, 1, [hidden, hidden]);
        var overlay = Image<Rgba64>.CopyFrom(2, 1, [default, color]);
        Assert.Equal(new[] { hidden, color }, image.DrawImage(overlay, 0, 0).Pixels.ToArray());
        Assert.Equal(hidden, image.DrawImage(overlay, 0, 0, 0).Pixels[1]);
    }

    [Fact]
    public void InvalidAmountsSizesAndOverlaysAreRejected()
    {
        var image = Image<Gray8>.FromBytes(1, 1, [1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Brightness(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Contrast(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Saturate(float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Opacity(1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.BinaryThreshold(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Pixelate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.DrawImage(image, 0, 0, -1));
        Assert.Throws<ArgumentNullException>(() => image.DrawImage(null!, 0, 0));
    }
}
