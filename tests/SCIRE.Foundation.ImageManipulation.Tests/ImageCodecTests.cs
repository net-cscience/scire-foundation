using SCIRE.Foundation.ImageManipulation.Codecs;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class ImageCodecTests
{
    [Fact]
    public void DecodeCompositesTransparentPngOverBlackInRgbOrder()
    {
        // Independent RGBA fixture with half-transparent red, transparent green and opaque blue-grey.
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABCAYAAAAb4BS0AAAAFUlEQVR4nGP4z8DQwPCfgUFAweE/ABmZA+7BW42HAAAAAElFTkSuQmCC");
        var frame = ImageCodec.Decode(png);
        Assert.Equal(new byte[] { 128, 0, 0, 0, 0, 0, 16, 32, 64 }, frame.Pixels.ToArray());
    }

    [Fact]
    public void PngPreservesEveryRgbSample()
    {
        var image = RgbImage.FromRgb24(2, 2, [255, 0, 0, 1, 2, 3, 0, 255, 0, 0, 0, 255]);
        var encoded = image.EncodePng();
        Assert.True(encoded.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));

        var decoded = ImageCodec.Decode(encoded, maxPixels: 4);
        Assert.Equal((2, 2), (decoded.Width, decoded.Height));
        Assert.Equal(image.Pixels.ToArray(), decoded.Pixels.ToArray());
        Assert.Throws<InvalidDataException>(() => ImageCodec.Decode(encoded, maxPixels: 3));
    }

    [Fact]
    public void JpegEncodesAnAspectPreservingThumbnail()
    {
        var image = RgbImage.FromRgb24(1, 1, [232, 106, 9]).Resize(64, 32);
        var encoded = image.ResizeToWidth(330).EncodeJpeg();
        Assert.True(encoded.AsSpan().StartsWith(new byte[] { 255, 216 }));

        var decoded = ImageCodec.Decode(encoded);
        Assert.Equal((330, 165), (decoded.Width, decoded.Height));
        for (var i = 0; i < 3; i++)
            Assert.InRange(Math.Abs(decoded.Pixels[i] - image.Pixels[i]), 0, 4);
    }

    [Fact]
    public void RejectsInvalidInputAndQuality()
    {
        Assert.Throws<InvalidDataException>(() => ImageCodec.Decode([]));
        Assert.Throws<InvalidDataException>(() => ImageCodec.Decode([1, 2, 3]));
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageCodec.Decode([1], maxPixels: 0));

        var image = RgbImage.FromRgb24(1, 1, [1, 2, 3]);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.EncodeJpeg(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.EncodeJpeg(101));
    }
}
