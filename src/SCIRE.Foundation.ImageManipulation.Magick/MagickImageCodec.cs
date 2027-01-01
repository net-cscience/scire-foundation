using ImageMagick;

namespace SCIRE.Foundation.ImageManipulation.Magick;

/// <summary>Optional raster codecs using the installed Magick.NET Q8 build and straight RGBA8 frames.</summary>
public sealed partial class MagickImageCodec : ISequenceCodec
{
    /// <summary>Reports available raster codecs, including ANI via the ICO and CUR readers.</summary>
    public CodecCapabilities GetCapabilities(ImageFormat format)
    {
        if (format == ImageFormat.Ani)
            return AniCapabilities();
        var reader = Coder(format);
        var writer = Writer(format);
        return new CodecCapabilities(reader?.SupportsReading == true, writer?.SupportsWriting == true,
            reader?.SupportsMultipleFrames == true && writer?.SupportsMultipleFrames == true);
    }

    /// <summary>Reads explicitly typed bytes and coalesces animated GIF and WebP frames onto their canvas.</summary>
    public SequenceResult Decode(ReadOnlySpan<byte> encoded, ImageFormat format, DecodeLimits? limits = null)
    {
        limits ??= new DecodeLimits();
        limits.Validate();
        if (format == ImageFormat.Ani)
            return DecodeAni(encoded, limits);
        if (Coder(format) is not { SupportsReading: true } coder)
            return new ImageReadError(ImageReadErrorKind.UnsupportedFormat, $"No reader for {format}.");
        if (encoded.IsEmpty)
            return Invalid("Empty image data.");

        try
        {
            // A signature may narrow the request, never select another decoder. Some formats lack magic bytes.
            var detected = MagickFormatInfo.Create(encoded);
            if (detected is not null && detected.ModuleFormat != coder.ModuleFormat)
                return Invalid($"Header does not match {format}.");

            // Ask for one extra frame to distinguish an oversized sequence from a complete one.
            var settings = new MagickReadSettings { Format = coder.Format, FrameCount = (uint)limits.MaxFrames + 1 };
            using var images = new MagickImageCollection();
            bool animated = format is ImageFormat.Gif or ImageFormat.Webp;
            images.Ping(encoded, settings);
            if (CheckSize(images, limits, animated) is { } headerError)
                return headerError;

            images.Read(encoded, settings);
            if (CheckSize(images, limits, animated) is { } dataError)
                return dataError;
            if (animated && images.Count > 1)
            {
                images.Coalesce();
                if (CheckSize(images, limits, false) is { } canvasError)
                    return canvasError;
            }

            var frames = new List<ImageFrame<Rgba32>>(images.Count);
            foreach (var frame in images)
            {
                using var pixels = frame.GetPixels();
                var bytes = pixels.ToByteArray(PixelMapping.RGBA);
                if (bytes is null || bytes.Length != (long)frame.Width * frame.Height * 4)
                    return Invalid("Incomplete RGBA frame.");
                var image = Image<Rgba32>.FromBytes((int)frame.Width, (int)frame.Height, bytes);
                var duration = frame.AnimationTicksPerSecond > 0
                    ? TimeSpan.FromSeconds((double)frame.AnimationDelay / frame.AnimationTicksPerSecond)
                    : TimeSpan.Zero;
                frames.Add(new ImageFrame<Rgba32>(image, duration));
            }

            if (images[0].AnimationIterations > int.MaxValue)
                return Invalid("Repeat count exceeds the supported range.");
            return new ImageSequence<Rgba32>(frames, (int)images[0].AnimationIterations);
        }
        catch (MagickException error)
        {
            return Invalid(error.Message);
        }
    }

    /// <summary>Encodes a sequence, rejecting unsupported multi-frame output instead of dropping frames.</summary>
    public byte[] Encode(ImageSequence<Rgba32> sequence, ImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        if (format == ImageFormat.Ani)
            return EncodeAni(sequence);
        if (Writer(format) is not { SupportsWriting: true } coder ||
            (sequence.Frames.Count > 1 && !coder.SupportsMultipleFrames))
            throw new NotSupportedException($"No writer for {sequence.Frames.Count} frame(s) of {format}.");

        using var images = new MagickImageCollection();
        foreach (var frame in sequence.Frames)
        {
            var source = frame.Image;
            var settings = new PixelReadSettings((uint)source.Width, (uint)source.Height, StorageType.Char, PixelMapping.RGBA);
            var image = new MagickImage(source.PixelBytes, settings);
            images.Add(image); // The collection owns every image from here.
            int ticks = format == ImageFormat.Gif ? 100 : 1000;
            image.AnimationTicksPerSecond = ticks;
            image.AnimationDelay = checked((uint)Math.Round(frame.Duration.TotalSeconds * ticks));
            image.AnimationIterations = (uint)sequence.RepeatCount;
            if (format == ImageFormat.Gif)
                image.GifDisposeMethod = GifDisposeMethod.Background;
        }
        var bytes = images.ToByteArray(coder.Format);
        if (format == ImageFormat.Cur)
            SetCursorDirectory(bytes);
        return bytes;
    }

    private static ImageReadError? CheckSize(MagickImageCollection images, DecodeLimits limits, bool animated)
    {
        if (images.Count == 0)
            return Invalid("Image has no frames.");
        if (images.Count > limits.MaxFrames)
            return new ImageReadError(ImageReadErrorKind.FrameLimitExceeded, "Frame count exceeds the limit.");

        long remaining = limits.MaxPixels;
        long canvasWidth = 0, canvasHeight = 0;
        foreach (var frame in images)
        {
            if (frame.Width == 0 || frame.Height == 0)
                return Invalid("Invalid frame dimensions.");
            // Divide before multiplying. Encoded dimensions are unsigned 32-bit values.
            if (frame.Width > Math.Min(remaining, Array.MaxLength / 4) / frame.Height)
                return TooLarge();
            remaining -= (long)frame.Width * frame.Height;
            if (!animated)
                continue;

            var page = frame.Page;
            canvasWidth = Math.Max(canvasWidth, Math.Max(page.Width, frame.Width + Math.Abs((long)page.X)));
            canvasHeight = Math.Max(canvasHeight, Math.Max(page.Height, frame.Height + Math.Abs((long)page.Y)));
        }

        if (animated && canvasWidth > Math.Min(limits.MaxPixels / images.Count, Array.MaxLength / 4) / canvasHeight)
            return TooLarge();
        return null;
    }

    private static ImageReadError TooLarge() =>
        new(ImageReadErrorKind.PixelLimitExceeded, "Total frame or canvas pixels exceed the decoding limit.");

    private static ImageReadError Invalid(string message) => new(ImageReadErrorKind.InvalidData, message);

    // HEIF specifies a container. The SCIRE writer uses AV1 and signals the AVIF brand.
    private static IMagickFormatInfo? Writer(ImageFormat format) =>
        Coder(format == ImageFormat.Heif ? ImageFormat.Avif : format);

    private static IMagickFormatInfo? Coder(ImageFormat format)
    {
        var native = format switch
        {
            ImageFormat.Bmp => MagickFormat.Bmp,
            ImageFormat.Gif => MagickFormat.Gif,
            ImageFormat.Cur => MagickFormat.Cur,
            ImageFormat.Ico => MagickFormat.Ico,
            ImageFormat.Tiff => MagickFormat.Tiff,
            ImageFormat.Tga => MagickFormat.Tga,
            ImageFormat.Pbm => MagickFormat.Pbm,
            ImageFormat.Pgm => MagickFormat.Pgm,
            ImageFormat.Ppm => MagickFormat.Ppm,
            ImageFormat.Qoi => MagickFormat.Qoi,
            ImageFormat.Webp => MagickFormat.WebP,
            ImageFormat.JpegXl => MagickFormat.Jxl,
            ImageFormat.Avif => MagickFormat.Avif,
            ImageFormat.Heif => MagickFormat.Heif,
            ImageFormat.Exr => MagickFormat.Exr,
            ImageFormat.Jpeg => MagickFormat.Jpeg,
            ImageFormat.Png => MagickFormat.Png,
            _ => MagickFormat.Unknown
        };
        return native == MagickFormat.Unknown ? null : MagickFormatInfo.Create(native);
    }
}
