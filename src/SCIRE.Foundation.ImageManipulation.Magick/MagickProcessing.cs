using ImageMagick;

namespace SCIRE.Foundation.ImageManipulation.Magick;

/// <summary>Access to the optional Magick.NET processing tools at RGBA8 precision.</summary>
public static class MagickProcessing
{
    /// <summary>
    /// Performs one or more native operations on a private copy, returning the resulting pixels.
    /// The synchronous callback must not dispose or retain the borrowed native image.
    /// </summary>
    public static Image<Rgba32> ApplyMagick(this Image<Rgba32> source, Action<IMagickImage<byte>> operation)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(operation);
        var settings = new PixelReadSettings((uint)source.Width, (uint)source.Height, StorageType.Char, PixelMapping.RGBA);
        using var image = new MagickImage(source.PixelBytes, settings);
        operation(image);
        if (image.Width == 0 || image.Height == 0 || image.Width > Array.MaxLength / 4 / image.Height)
            throw new InvalidOperationException("The resulting dimensions exceed the RGBA8 buffer limit.");
        using var pixels = image.GetPixels();
        var bytes = pixels.ToByteArray(PixelMapping.RGBA)
            ?? throw new InvalidOperationException("The operation produced no pixels.");
        return Image<Rgba32>.FromBytes((int)image.Width, (int)image.Height, bytes);
    }
}
