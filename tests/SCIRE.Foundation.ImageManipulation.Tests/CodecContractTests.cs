using SCIRE.Foundation.ImageManipulation.Codecs;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class CodecContractTests
{
    private readonly IImageDecoder _decoder = new SkiaImageCodec();
    private readonly IImageEncoder _encoder = new SkiaImageCodec();

    [Fact]
    public void PngReadsOnlyTheSuppliedSliceAndOwnsDecodedPixels()
    {
        var source = Image<Bgra32>.FromBytes(2, 1, [77, 32, 121, 63, 3, 2, 1, 255]);
        var png = _encoder.Encode(source, new Png());
        var buffer = new byte[png.Length + 10];
        png.CopyTo(buffer, 3);
        var slice = buffer.AsSpan(3, png.Length);

        var header = Assert.IsType<ImageInfo>(_decoder.Identify(slice).Value);
        Assert.Equal(new ImageInfo(2, 1, ImageFormat.Png, true), header);
        var decoded = Assert.IsType<Image<Rgba32>>(_decoder.Decode(slice, maxPixels: 2).Value);
        Array.Clear(buffer);

        Assert.Equal(new byte[] { 121, 32, 77, 63, 1, 2, 3, 255 }, decoded.PixelBytes.ToArray());
    }

    [Fact]
    public void JpegCompositesStraightAlphaOverTheRequestedMatte()
    {
        var image = Image<Rgba32>.Create(8, 8, row => row.Fill(new Rgba32(255, 0, 0, 128)));
        var jpeg = _encoder.Encode(image, new Jpeg(100, new Rgb24(0, 0, 255)));

        Assert.Equal(new ImageInfo(8, 8, ImageFormat.Jpeg, false), Assert.IsType<ImageInfo>(_decoder.Identify(jpeg).Value));
        var pixel = Assert.IsType<Image<Rgba32>>(_decoder.Decode(jpeg).Value).Pixels[0];
        Assert.InRange((int)pixel.R, 125, 131);
        Assert.InRange((int)pixel.G, 0, 3);
        Assert.InRange((int)pixel.B, 124, 130);
        Assert.Equal((byte)255, pixel.A);
    }

    [Fact]
    public void ReportsMalformedAndUnsupportedDataAndBudgetFailuresSeparately()
    {
        var png = _encoder.Encode(Image<Gray8>.FromBytes(2, 1, [0, 255]), new Png());
        var gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw==");

        Assert.True(_decoder.Identify([]) is ImageReadError { Kind: ImageReadErrorKind.InvalidData });
        Assert.True(_decoder.Decode(png.AsSpan(1)) is ImageReadError { Kind: ImageReadErrorKind.InvalidData });
        Assert.True(_decoder.Decode(png.AsSpan(0, 8)) is ImageReadError { Kind: ImageReadErrorKind.InvalidData });
        Assert.True(_decoder.Decode(gif) is ImageReadError { Kind: ImageReadErrorKind.UnsupportedFormat });
        Assert.True(_decoder.Decode(png, 1) is ImageReadError { Kind: ImageReadErrorKind.PixelLimitExceeded });
    }

    [Fact]
    public void RejectsInvalidRequestsBeforeEncodingOrDecoding()
    {
        var image = Image<Rgb24>.FromBytes(1, 1, [1, 2, 3]);
        Assert.Throws<ArgumentException>(() => _encoder.Encode(image, default));
        Assert.Throws<ArgumentOutOfRangeException>(() => _encoder.Encode(image, new Jpeg(101)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _decoder.Decode([], maxPixels: 0));
    }
}
