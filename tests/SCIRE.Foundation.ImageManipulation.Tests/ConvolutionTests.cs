namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class ConvolutionTests
{
    [Fact]
    public void ConvolveReversesKernelAndClampsAtBothImageEdges()
    {
        var image = Image<Gray16>.CopyFrom(2, 2, [new(1), new(2), new(3), new(4)]);
        var right = image.Convolve([1, 0, 0], 3, 1);
        var above = image.Convolve([0, 0, 1], 1, 3);
        Assert.Equal(new Gray16[] { new(2), new(2), new(4), new(4) }, right.Pixels.ToArray());
        Assert.Equal(new Gray16[] { new(1), new(2), new(1), new(2) }, above.Pixels.ToArray());
        Assert.Equal(new Gray16(1), image.Pixels[0]);
    }

    [Fact]
    public void SignedKernelPreservesCenterAlphaAndExtendedRange()
    {
        var image = Image<RgbaVector>.CopyFrom(1, 1, [new(2, -0.5f, 0, 0.25f)]);
        var filtered = image.Convolve([-2], 1, 1);
        Assert.Equal(new RgbaVector(-4, 1, 0, 0.25f), filtered.Pixels[0]);
    }

    [Fact]
    public void BoxBlurUsesPremultipliedColorAndRepeatsBorders()
    {
        var image = Image<Rgba32>.CopyFrom(2, 1, [new(255, 0, 0, 255), new(0, 0, 255, 0)]);
        var result = image.BoxBlur(1);
        Assert.Equal(new Rgba32(255, 0, 0, 170), result.Pixels[0]);
        Assert.Equal(new Rgba32(255, 0, 0, 85), result.Pixels[1]);
        Assert.Same(image, image.BoxBlur(0));
    }

    [Fact]
    public void GaussianPreservesLowBitsAndDoesNotLeakHiddenColors()
    {
        var flat = Image<Rgba64>.CopyFrom(1, 1, [new(1, 258, 65534, 32769)]);
        Assert.Equal(flat.Pixels[0], flat.GaussianBlur(1).Pixels[0]);
        Assert.Equal(flat.Pixels[0], flat.GaussianSharpen(1).Pixels[0]);

        var impulse = Image<Rgba32>.CopyFrom(3, 1,
            [new(0, 0, 255, 0), new(255, 0, 0, 255), new(0, 0, 255, 0)]);
        var blurred = impulse.GaussianBlur(1);
        Assert.Equal(new Rgba32(255, 0, 0, 102), blurred.Pixels[1]);
        Assert.Equal(new Rgba32(255, 0, 0, 62), blurred.Pixels[0]);
        Assert.Equal(blurred.Pixels[0], blurred.Pixels[2]);
    }

    [Fact]
    public void UnsharpMaskRetainsAlphaAndExtendedValues()
    {
        var image = Image<RgbaVector>.CopyFrom(3, 1,
            [new(0, 0, 0, 0.5f), new(1, 0, 0, 0.5f), new(0, 0, 0, 0.5f)]);
        var result = image.GaussianSharpen(1);
        Assert.InRange(result.Pixels[1].R, 1.600f, 1.602f);
        Assert.InRange(result.Pixels[0].R, -0.243f, -0.241f);
        Assert.Equal(0.5f, result.Pixels[1].A);
        Assert.Same(image, image.GaussianSharpen(1, 0));
    }

    [Fact]
    public void SobelFindsBothDirectionsOfAUnitStep()
    {
        var image = Image<Gray8>.FromBytes(4, 1, [0, 0, 255, 255]);
        var expected = new byte[] { 0, 255, 255, 0 };
        Assert.Equal(expected, image.DetectEdges().PixelBytes.ToArray());
        Assert.Equal(expected, image.Rotate(QuarterTurn.Clockwise90).DetectEdges().PixelBytes.ToArray());
        var hidden = Image<Rgba32>.CopyFrom(2, 1, [new(0, 0, 0, 100), new(255, 255, 255, 0)]);
        Assert.Equal(new Rgba32(0, 0, 0, 100), hidden.DetectEdges().Pixels[0]);
    }

    [Fact]
    public void RejectsInvalidKernelsAndFilterParametersBeforeAllocating()
    {
        var image = Image<Gray8>.FromBytes(1, 1, [42]);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Convolve([1, 1], 2, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Convolve([], 1, -1));
        Assert.Throws<ArgumentException>(() => image.Convolve([1], int.MaxValue, int.MaxValue));
        Assert.Throws<ArgumentException>(() => image.Convolve([float.NaN], 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.BoxBlur(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.BoxBlur(int.MaxValue));
        foreach (float invalid in new[] { 0f, -1f, float.NaN, float.PositiveInfinity, float.MaxValue })
            Assert.Throws<ArgumentOutOfRangeException>(() => image.GaussianBlur(invalid));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.GaussianSharpen(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.GaussianSharpen(1, float.NaN));
    }
}
