using SCIRE.Foundation.ImageManipulation.Magick;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class MagickImageCodecTests
{
    private readonly ISequenceCodec _codec = new MagickImageCodec();

    [Theory]
    [InlineData(ImageFormat.Bmp)]
    [InlineData(ImageFormat.Png)]
    [InlineData(ImageFormat.Tiff)]
    [InlineData(ImageFormat.Ppm)]
    [InlineData(ImageFormat.Qoi)]
    public void RoundTripsOpaquePixelsThroughExplicitRasterCoder(ImageFormat format)
    {
        var capabilities = _codec.GetCapabilities(format);
        Assert.True(capabilities.CanRead && capabilities.CanWrite);
        var source = Image<Rgba32>.FromBytes(2, 1, [221, 31, 7, 255, 8, 92, 243, 255]);
        var sequence = new ImageSequence<Rgba32>([new ImageFrame<Rgba32>(source, TimeSpan.Zero)]);
        var encoded = _codec.Encode(sequence, format);
        var decoded = Assert.IsType<ImageSequence<Rgba32>>(_codec.Decode(encoded, format).Value);
        Assert.Equal(source.PixelBytes.ToArray(), Assert.Single(decoded.Frames).Image.PixelBytes.ToArray());
    }

    [Fact]
    public void PngPreservesStraightAlphaAndRejectsMismatchedRequests()
    {
        var source = Image<Rgba32>.FromBytes(1, 1, [13, 72, 161, 64]);
        var encoded = _codec.Encode(new ImageSequence<Rgba32>([new(source, TimeSpan.Zero)]), ImageFormat.Png);
        var decoded = Assert.IsType<ImageSequence<Rgba32>>(_codec.Decode(encoded, ImageFormat.Png).Value);
        Assert.Equal(source.Pixels[0], decoded.Frames[0].Image.Pixels[0]);
        Assert.True(_codec.Decode(encoded, ImageFormat.Jpeg) is ImageReadError { Kind: ImageReadErrorKind.InvalidData });
    }

    [Fact]
    public void GifPreservesOrderAndTimingAndRejectsExcessFramesOrTotalPixels()
    {
        var sequence = Animation();
        Assert.True(_codec.GetCapabilities(ImageFormat.Gif).MultipleFrames);
        var encoded = _codec.Encode(sequence, ImageFormat.Gif);
        var result = _codec.Decode(encoded, ImageFormat.Gif, new DecodeLimits(8, 2));
        var decoded = Assert.IsType<ImageSequence<Rgba32>>(result.Value);

        Assert.Equal(2, decoded.Frames.Count);
        Assert.Equal(sequence.RepeatCount, decoded.RepeatCount);
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(sequence.Frames[i].Duration, decoded.Frames[i].Duration);
            Assert.Equal(sequence.Frames[i].Image.Pixels[0], decoded.Frames[i].Image.Pixels[0]);
        }
        Assert.True(_codec.Decode(encoded, ImageFormat.Gif, new DecodeLimits(MaxFrames: 1))
            is ImageReadError { Kind: ImageReadErrorKind.FrameLimitExceeded });
        Assert.True(_codec.Decode(encoded, ImageFormat.Gif, new DecodeLimits(MaxPixels: 7))
            is ImageReadError { Kind: ImageReadErrorKind.PixelLimitExceeded });
    }

    [Fact]
    public void RejectsUnknownFormatsAndInvalidRequests()
    {
        var unknown = (ImageFormat)int.MaxValue;
        Assert.Equal(new CodecCapabilities(false, false, false), _codec.GetCapabilities(unknown));
        Assert.True(_codec.Decode([1], unknown) is ImageReadError { Kind: ImageReadErrorKind.UnsupportedFormat });
        Assert.True(_codec.Decode([], ImageFormat.Bmp) is ImageReadError { Kind: ImageReadErrorKind.InvalidData });
        Assert.Throws<ArgumentOutOfRangeException>(() => _codec.Decode([1], ImageFormat.Bmp, new DecodeLimits(0)));
        Assert.Throws<NotSupportedException>(() => _codec.Encode(Animation(), ImageFormat.Jpeg));
    }

    private static ImageSequence<Rgba32> Animation()
    {
        var red = Image<Rgba32>.Create(2, 2, pixels => pixels.Fill(new Rgba32(255, 0, 0, 255)));
        var blue = Image<Rgba32>.Create(2, 2, pixels => pixels.Fill(new Rgba32(0, 0, 255, 255)));
        return new ImageSequence<Rgba32>([new(red, TimeSpan.FromMilliseconds(70)),
            new(blue, TimeSpan.FromMilliseconds(120))], repeatCount: 3);
    }
}
