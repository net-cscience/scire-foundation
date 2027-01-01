using SkiaSharp;

namespace SCIRE.Foundation.ImageManipulation.Codecs;

/// <summary>Synchronous JPEG and PNG adapter. Each call owns its native resources.</summary>
public sealed class SkiaImageCodec : IImageDecoder, IImageEncoder
{
    /// <summary>Reads format and dimensions without allocating a frame.</summary>
    public IdentifyResult Identify(ReadOnlySpan<byte> encoded) =>
        WithCodec<IdentifyResult>(encoded, static (_, info) => info, static error => error);

    /// <summary>Decodes the first frame in stored orientation with straight alpha.</summary>
    public DecodeResult Decode(ReadOnlySpan<byte> encoded, int maxPixels = 64_000_000)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPixels);
        return WithCodec<DecodeResult>(encoded, (codec, info) => ReadPixels(codec, info, maxPixels),
            static error => error);
    }

    private static unsafe TResult WithCodec<TResult>(ReadOnlySpan<byte> encoded,
        Func<SKCodec, ImageInfo, TResult> read, Func<ImageReadError, TResult> fail)
    {
        if (encoded.IsEmpty)
            return fail(new ImageReadError(ImageReadErrorKind.InvalidData, "The encoded image is empty."));

        // Skia borrows the caller's bytes. Dispose both native objects before releasing the pin.
        fixed (byte* input = encoded)
        {
            using var data = SKData.Create((IntPtr)input, encoded.Length);
            using var codec = SKCodec.Create(data);
            if (codec is null)
                return fail(new ImageReadError(ImageReadErrorKind.InvalidData, "Unrecognized image data."));

            var format = codec.EncodedFormat;
            if (format is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg))
                return fail(new ImageReadError(ImageReadErrorKind.UnsupportedFormat, $"Unsupported format {format}."));

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0)
                return fail(new ImageReadError(ImageReadErrorKind.InvalidData, "Invalid image dimensions."));

            return read(codec, new ImageInfo(info.Width, info.Height,
                format == SKEncodedImageFormat.Png ? ImageFormat.Png : ImageFormat.Jpeg, !info.IsOpaque));
        }
    }

    private static unsafe DecodeResult ReadPixels(SKCodec codec, ImageInfo info, int maxPixels)
    {
        long count = (long)info.Width * info.Height;
        if (count > maxPixels || count > Array.MaxLength / 4)
            return new ImageReadError(ImageReadErrorKind.PixelLimitExceeded, "Image exceeds the decoding limit.");

        var output = new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888,
            info.HasAlpha ? SKAlphaType.Unpremul : SKAlphaType.Opaque);
        var status = default(SKCodecResult);
        var image = Image<Rgba32>.Create(info.Width, info.Height, pixels =>
        {
            // The destination is the final packed image, with no intermediate native bitmap.
            fixed (Rgba32* destination = pixels)
                status = codec.GetPixels(output, (IntPtr)destination);
        });
        if (status != SKCodecResult.Success)
            return new ImageReadError(ImageReadErrorKind.InvalidData, $"Image decoding failed ({status}).");
        return image;
    }

    /// <summary>Preserves alpha for PNG and composites over the configured JPEG background.</summary>
    public byte[] Encode<TPixel>(Image<TPixel> image, ImageEncoding encoding)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        ArgumentNullException.ThrowIfNull(image);
        return encoding switch
        {
            Png => EncodePixels(image.ConvertTo<Rgba32>(), SKEncodedImageFormat.Png, 100),
            Jpeg { Quality: < 1 or > 100 } => throw new ArgumentOutOfRangeException(nameof(encoding),
                "JPEG quality must be between 1 and 100."),
            Jpeg jpeg => EncodePixels(Flatten(image, jpeg.Background), SKEncodedImageFormat.Jpeg, jpeg.Quality),
            null => throw new ArgumentException("An encoding is required.", nameof(encoding))
        };
    }

    private static Image<Rgba32> Flatten<TPixel>(Image<TPixel> image, Rgb24 background)
        where TPixel : unmanaged, IPixel<TPixel> =>
        Image<Rgba32>.Create(image.Width, image.Height, pixels =>
        {
            var source = image.Pixels;
            for (var i = 0; i < pixels.Length; i++)
            {
                var color = source[i].ToVector4();
                pixels[i] = Rgb24.FromVector4(System.Numerics.Vector4.Lerp(background.ToVector4(), color, color.W)).ToRgba32();
            }
        });

    private static unsafe byte[] EncodePixels(Image<Rgba32> image, SKEncodedImageFormat format, int quality)
    {
        var info = new SKImageInfo(image.Width, image.Height, SKColorType.Rgba8888,
            format == SKEncodedImageFormat.Png ? SKAlphaType.Unpremul : SKAlphaType.Opaque);
        // The pixmap references the packed pixels only for this synchronous encode.
        fixed (Rgba32* input = image.Pixels)
        {
            using var pixmap = new SKPixmap(info, (IntPtr)input);
            using var encoded = pixmap.Encode(format, quality)
                ?? throw new InvalidOperationException($"Could not encode the frame as {format}.");
            return encoded.ToArray();
        }
    }
}
