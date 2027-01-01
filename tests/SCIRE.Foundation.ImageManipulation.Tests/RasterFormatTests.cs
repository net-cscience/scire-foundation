using SCIRE.Foundation.ImageManipulation.Magick;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class RasterFormatTests
{
    [Theory]
    [InlineData(ImageFormat.Cur)]
    [InlineData(ImageFormat.Ico)]
    [InlineData(ImageFormat.Pbm)]
    [InlineData(ImageFormat.Pgm)]
    [InlineData(ImageFormat.Tga)]
    [InlineData(ImageFormat.Jpeg)]
    [InlineData(ImageFormat.Webp)]
    [InlineData(ImageFormat.JpegXl)]
    [InlineData(ImageFormat.Avif)]
    [InlineData(ImageFormat.Heif)]
    [InlineData(ImageFormat.Exr)]
    public void RoundTripPreservesGeometryAndBlackWhiteRegions(ImageFormat format)
    {
        var codec = new MagickImageCodec();
        var capability = codec.GetCapabilities(format);
        Assert.True(capability.CanRead && capability.CanWrite, $"{format} reported {capability}");
        var frame = Image<Rgba32>.Create(16, 16, pixels =>
        {
            pixels[..128].Fill(new Rgba32(0, 0, 0, 255));
            pixels[128..].Fill(new Rgba32(255, 255, 255, 255));
        });
        var encoded = codec.Encode(new ImageSequence<Rgba32>([new(frame, TimeSpan.Zero)]), format);
        if (format is ImageFormat.Heif or ImageFormat.Avif)
            Assert.True(encoded.AsSpan(4).StartsWith("ftypavif"u8), "Expected an AV1 image in an AVIF container.");
        var result = codec.Decode(encoded, format);
        if (result is ImageReadError error)
            Assert.Fail($"{format} failed to decode: {error}");
        var output = Assert.Single(Assert.IsType<ImageSequence<Rgba32>>(result.Value).Frames).Image;
        Assert.Equal((16, 16), (output.Width, output.Height));
        Assert.InRange((int)output.GetRow(2)[5].R, 0, 16);
        Assert.InRange((int)output.GetRow(13)[5].R, 239, 255);
    }
}
