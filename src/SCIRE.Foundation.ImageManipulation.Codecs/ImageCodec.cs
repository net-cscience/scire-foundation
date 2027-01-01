using SkiaSharp;

namespace SCIRE.Foundation.ImageManipulation.Codecs;

/// <summary>Converts JPEG and PNG byte streams to and from SCIRE RGB frames.</summary>
public static class ImageCodec
{
    /// <summary>
    /// Decodes the first frame in stored pixel orientation. Transparency is composited over black.
    /// Rejects images above the pixel budget before allocating the decoded buffer.
    /// </summary>
    public static RgbImage Decode(ReadOnlySpan<byte> encoded, int maxPixels = 64_000_000)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPixels);
        if (encoded.IsEmpty)
            throw new InvalidDataException("The encoded image is empty.");

        using var data = SKData.CreateCopy(encoded);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg))
            throw new InvalidDataException("Expected a PNG or JPEG image.");

        var info = codec.Info;
        var count = (long)info.Width * info.Height;
        if (info.Width <= 0 || info.Height <= 0 || count > maxPixels || count > Array.MaxLength / 4)
            throw new InvalidDataException("Image dimensions exceed the decoding limit.");

        var output = new SKImageInfo(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var status = codec.GetPixels(output, out var pixels);
        if (status != SKCodecResult.Success)
            throw new InvalidDataException($"Could not decode the image ({status}).");

        return RgbImage.FromBgra32(output.Width, output.Height, pixels);
    }

    /// <summary>Encodes all RGB samples losslessly as a PNG.</summary>
    public static byte[] EncodePng(this RgbImage image) => Encode(image, SKEncodedImageFormat.Png, 100);

    /// <summary>Encodes a JPEG with quality from 1 to 100, defaulting to 85.</summary>
    public static byte[] EncodeJpeg(this RgbImage image, int quality = 85)
    {
        if (quality is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(quality));
        return Encode(image, SKEncodedImageFormat.Jpeg, quality);
    }

    private static byte[] Encode(RgbImage image, SKEncodedImageFormat format, int quality)
    {
        ArgumentNullException.ThrowIfNull(image);
        if ((long)image.Width * image.Height > int.MaxValue / 4)
            throw new ArgumentOutOfRangeException(nameof(image), "The frame exceeds the BGRA buffer limit.");

        var info = new SKImageInfo(image.Width, image.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var bitmap = new SKBitmap(info);
        image.CopyBgra32To(bitmap.GetPixelSpan(), bitmap.RowBytes);
        using var encoded = bitmap.Encode(format, quality)
            ?? throw new InvalidOperationException($"Could not encode the frame as {format}.");
        return encoded.ToArray();
    }
}
