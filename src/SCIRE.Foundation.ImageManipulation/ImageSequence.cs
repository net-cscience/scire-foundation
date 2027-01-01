namespace SCIRE.Foundation.ImageManipulation;

/// <summary>An owned frame and its display duration. Zero denotes an untimed image or page.</summary>
public sealed record ImageFrame<TPixel>(Image<TPixel> Image, TimeSpan Duration) where TPixel : unmanaged, IPixel<TPixel>;

/// <summary>An ordered, nonempty collection of frames. Pages may differ in size.</summary>
public sealed class ImageSequence<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Snapshots frame order, retaining references to the immutable rasters.</summary>
    public ImageSequence(IEnumerable<ImageFrame<TPixel>> frames, int repeatCount = 0)
    {
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentOutOfRangeException.ThrowIfNegative(repeatCount);
        var copy = frames.ToArray();
        if (copy.Length == 0 || copy.Any(f => f?.Image is null || f.Duration < TimeSpan.Zero))
            throw new ArgumentException("Expected one or more valid frames with nonnegative durations.", nameof(frames));
        Frames = Array.AsReadOnly(copy);
        RepeatCount = repeatCount;
    }

    /// <summary>Frames in presentation order.</summary>
    public IReadOnlyList<ImageFrame<TPixel>> Frames { get; }

    /// <summary>Animation loop count. Zero means infinite for formats with looping.</summary>
    public int RepeatCount { get; }
}

/// <summary>Supported operations for one requested format on the current host.</summary>
public sealed record CodecCapabilities(bool CanRead, bool CanWrite, bool MultipleFrames);

/// <summary>Maximum total decoded pixels across all frames and maximum frame count.</summary>
public sealed record DecodeLimits(int MaxPixels = 64_000_000, int MaxFrames = 128)
{
    /// <summary>Rejects nonpositive budgets.</summary>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxPixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxFrames);
    }
}

/// <summary>All decoded frames in presentation order or a read failure.</summary>
public union SequenceResult(ImageSequence<Rgba32>, ImageReadError);

/// <summary>Explicit-format raster adapter for stills, animations and multi-page images at RGBA8 precision.</summary>
public interface ISequenceCodec
{
    /// <summary>Queries the codec before requesting an operation.</summary>
    CodecCapabilities GetCapabilities(ImageFormat format);

    /// <summary>Reads an explicitly selected format within a combined frame and pixel budget.</summary>
    SequenceResult Decode(ReadOnlySpan<byte> encoded, ImageFormat format, DecodeLimits? limits = null);

    /// <summary>Writes the sequence in the requested format, rejecting unsupported combinations.</summary>
    byte[] Encode(ImageSequence<Rgba32> sequence, ImageFormat format);
}
