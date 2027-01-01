namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Extends the processing pipeline without depending on the source's storage layout.</summary>
public interface IImageProcessor<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Processes the source without changing it and returns an owned image.</summary>
    Image<TPixel> Process(IReadOnlyImage<TPixel> source);
}

/// <summary>Edits one row of the output during a synchronous callback.</summary>
public delegate void PixelRowOperation<TPixel>(int y, Span<TPixel> row) where TPixel : unmanaged;

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Runs a custom image processor, which may change the image dimensions.</summary>
    public Image<TPixel> Apply(IImageProcessor<TPixel> processor)
    {
        ArgumentNullException.ThrowIfNull(processor);
        return processor.Process(this) ?? throw new InvalidOperationException("The processor returned no image.");
    }

    /// <summary>Invokes the callback in top-to-bottom order on a fresh copy of the source.</summary>
    public Image<TPixel> ProcessRows(PixelRowOperation<TPixel> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var result = CopyFrom(Width, Height, _pixels);
        for (var y = 0; y < Height; y++)
            operation(y, result.Row(y));
        return result;
    }
}
