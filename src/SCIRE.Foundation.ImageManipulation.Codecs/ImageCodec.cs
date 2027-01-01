namespace SCIRE.Foundation.ImageManipulation.Codecs;

/// <summary>Compatibility helpers for opaque RGB frames and exception-based decoding.</summary>
public static class ImageCodec
{
    private static readonly SkiaImageCodec Codec = new();

    /// <summary>Decodes a JPEG or PNG in stored orientation and composites over black.</summary>
    public static RgbImage Decode(ReadOnlySpan<byte> encoded, int maxPixels = 64_000_000) =>
        Codec.Decode(encoded, maxPixels) switch
        {
            Image<Rgba32> image => new RgbImage(image.CompositeOver(default)),
            ImageReadError error => throw new InvalidDataException(error.Message),
            null => throw new InvalidOperationException("Decoder returned an empty result.")
        };

    /// <summary>Encodes all RGB samples losslessly as a PNG.</summary>
    public static byte[] EncodePng(this RgbImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return Codec.Encode(image.Image, new Png());
    }

    /// <summary>Encodes a JPEG with quality from 1 to 100, defaulting to 85.</summary>
    public static byte[] EncodeJpeg(this RgbImage image, int quality = 85)
    {
        ArgumentNullException.ThrowIfNull(image);
        return Codec.Encode(image.Image, new Jpeg(quality));
    }
}
