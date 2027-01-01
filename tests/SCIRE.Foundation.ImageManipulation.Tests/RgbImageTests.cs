namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class RgbImageTests
{
    [Fact]
    public void ImportCopiesRowsBeforeTheDecoderReusesItsBuffer()
    {
        byte[] buffer = [1, 2, 3, 4, 5, 6, 99, 99, 7, 8, 9, 10, 11, 12];
        var image = RgbImage.FromRgb24(2, 2, buffer, stride: 8);
        Array.Clear(buffer);

        Assert.Equal((2, 2), (image.Width, image.Height));
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, image.Pixels.ToArray());
        Assert.Equal(new byte[] { 7, 8, 9, 10, 11, 12 }, image.GetRow(1).ToArray());
        Assert.Throws<ArgumentOutOfRangeException>(() => { image.GetRow(2); });
    }

    [Fact]
    public void BgraImportIgnoresAlphaAndSkipsPadding()
    {
        byte[] source = [3, 2, 1, 0, 99, 6, 5, 4, 255];
        var image = RgbImage.FromBgra32(1, 2, source, stride: 5);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, image.Pixels.ToArray());
        Assert.Throws<ArgumentException>(() => RgbImage.FromBgra32(1, 2, source, stride: 6));
    }

    [Fact]
    public void OcrExportWritesOpaqueBgraAndPreservesPadding()
    {
        var image = RgbImage.FromRgb24(1, 2, [1, 2, 3, 4, 5, 6, 99]);
        var buffer = new byte[10];
        Array.Fill(buffer, (byte)42);
        image.CopyBgra32To(buffer, stride: 5);

        Assert.Equal(new byte[] { 3, 2, 1, 255, 42, 6, 5, 4, 255, 42 }, buffer);
    }

    [Fact]
    public void ImportAndExportValidateStrideAndBufferCapacity()
    {
        Assert.ThrowsAny<ArgumentException>(() => RgbImage.FromRgb24(2, 2, new byte[12], stride: 5));
        Assert.Throws<ArgumentException>(() => RgbImage.FromRgb24(2, 2, new byte[13], stride: 8));
        var image = RgbImage.FromRgb24(2, 2, new byte[12]);
        Assert.ThrowsAny<ArgumentException>(() => image.CopyBgra32To(new byte[16], stride: 7));
        Assert.Throws<ArgumentException>(() => image.CopyBgra32To(new byte[17], stride: 10));
    }

    [Fact]
    public void CropAndMasksUseTheSameHalfOpenBoundsAndLeaveSourceUnchanged()
    {
        byte[] pixels = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
        var image = RgbImage.FromRgb24(2, 2, pixels);
        var right = new PixelRect(1, 0, 1, 2);
        var crop = image.Crop(right);
        var keep = image.KeepOnly(right);
        var mask = image.MaskOut(right, new Rgb24(20, 30, 40));

        Assert.Equal((1, 2), (crop.Width, crop.Height));
        Assert.Equal(new byte[] { 4, 5, 6, 10, 11, 12 }, crop.Pixels.ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 4, 5, 6, 0, 0, 0, 10, 11, 12 }, keep.Pixels.ToArray());
        Assert.Equal(new byte[] { 1, 2, 3, 20, 30, 40, 7, 8, 9, 20, 30, 40 }, mask.Pixels.ToArray());
        Assert.Equal(pixels, image.Pixels.ToArray());
    }

    [Fact]
    public void ExtractInterpolatesAtPixelCentersWithoutSamplingOutsideTheCrop()
    {
        var image = RgbImage.FromRgb24(4, 1, [255, 255, 255, 0, 1, 255, 102, 51, 1, 255, 255, 255]);
        var result = image.Extract(new PixelRect(1, 0, 2, 1));

        Assert.Equal((4, 1), (result.Width, result.Height));
        Assert.Equal(new byte[] { 0, 1, 255, 26, 14, 192, 77, 39, 65, 102, 51, 1 }, result.Pixels.ToArray());
    }

    [Fact]
    public void ResizeToOnePixelAveragesTheFourCenterSamplesAndRoundsHalfUp()
    {
        var image = RgbImage.FromRgb24(2, 2, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);
        Assert.Equal(new byte[] { 6, 7, 8 }, image.Resize(1, 1).Pixels.ToArray());
    }

    [Fact]
    public void ThumbnailSizingAllowsUpscalingAndCentersOddPadding()
    {
        var image = RgbImage.FromRgb24(64, 32, new byte[64 * 32 * 3]);
        var thumbnail = image.ResizeToWidth(330);
        var padded = image.PadTo(390, 220, new Rgb24(1, 2, 3));

        Assert.Equal((330, 165), (thumbnail.Width, thumbnail.Height));
        Assert.Equal((390, 220), (padded.Width, padded.Height));
        // 195 image rows, with 12 rows above and 13 below.
        Assert.Equal(new byte[] { 1, 2, 3, 0, 0, 0 }, padded.Pixels.Slice(12 * 390 * 3 - 3, 6).ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 1, 2, 3 }, padded.Pixels.Slice(207 * 390 * 3 - 3, 6).ToArray());
    }

    [Fact]
    public void FitWithinHonorsBothLimitsWithoutUpscaling()
    {
        var image = RgbImage.FromRgb24(64, 32, new byte[64 * 32 * 3]);
        var small = image.FitWithin(48, 10);
        var unchanged = small.FitWithin(100, 100);
        Assert.Equal((20, 10), (small.Width, small.Height));
        Assert.Equal((20, 10), (unchanged.Width, unchanged.Height));
    }

    [Theory]
    [InlineData(-1, 0, 1, 1)]
    [InlineData(0, 0, 1, 0)]
    [InlineData(1, 1, 2, 1)]
    [InlineData(1, 0, int.MaxValue, 1)]
    [InlineData(0, int.MaxValue, 1, 1)]
    public void RejectsEmptyOrOutOfFrameRegions(int x, int y, int width, int height)
    {
        var image = RgbImage.FromRgb24(2, 2, new byte[12]);
        var region = new PixelRect(x, y, width, height);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Crop(region));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.KeepOnly(region));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.MaskOut(region));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Extract(region));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void RejectsInvalidDimensionsBeforeAllocation(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RgbImage.FromRgb24(width, height, Array.Empty<byte>()));
        var image = RgbImage.FromRgb24(1, 1, [1, 2, 3]);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Resize(width, height));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.PadTo(width, height));
    }
}
