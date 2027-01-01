namespace SCIRE.Foundation.ImageManipulation;

/// <summary>An opaque color in red, green, blue order. The default value is black.</summary>
public readonly record struct Rgb24(byte R, byte G, byte B);

/// <summary>A top-left pixel origin and size. The right and bottom edges are exclusive.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>
/// An immutable, top-down RGB24 frame. Each transformation preserves its source.
/// The frame owns its bytes, so the decoder can immediately reuse its input buffer.
/// </summary>
public sealed partial class RgbImage
{
    private readonly byte[] _pixels;

    private RgbImage(int width, int height)
    {
        CheckSize(width, height);
        Width = width;
        Height = height;
        _pixels = new byte[width * height * 3];
    }

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>All pixel bytes in row-major RGB order, without row padding.</summary>
    public ReadOnlySpan<byte> Pixels => _pixels;

    /// <summary>Copies RGB24 pixels. Stride is in bytes and defaults to a tightly packed row.</summary>
    public static RgbImage FromRgb24(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
    {
        CheckSize(width, height);
        var rowBytes = width * 3;
        stride = CheckStride(stride, rowBytes, height, pixels.Length, nameof(pixels));
        var image = new RgbImage(width, height);
        if (stride == rowBytes)
            pixels[..image._pixels.Length].CopyTo(image._pixels);
        else
            for (var y = 0; y < height; y++)
                pixels.Slice(y * stride, rowBytes).CopyTo(image.Row(y));

        return image;
    }

    /// <summary>
    /// Copies the color channels from BGRA32, ignoring alpha. Premultiplied input gives
    /// colors composited over black. Stride is in bytes and defaults to a packed row.
    /// </summary>
    public static RgbImage FromBgra32(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
    {
        CheckSize(width, height);
        if (width > int.MaxValue / 4)
            throw new ArgumentOutOfRangeException(nameof(width), "A BGRA row exceeds the span limit.");
        stride = CheckStride(stride, width * 4, height, pixels.Length, nameof(pixels));
        var image = new RgbImage(width, height);
        for (var y = 0; y < height; y++)
        {
            var source = pixels.Slice(y * stride, width * 4);
            var target = image.Row(y);
            for (var x = 0; x < width; x++)
            {
                target[3 * x] = source[4 * x + 2];
                target[3 * x + 1] = source[4 * x + 1];
                target[3 * x + 2] = source[4 * x];
            }
        }
        return image;
    }

    /// <summary>Returns the packed RGB bytes of one zero-based row.</summary>
    public ReadOnlySpan<byte> GetRow(int y)
    {
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        return Row(y);
    }

    /// <summary>Writes opaque BGRA32 pixels, preserving any padding between rows. Stride is in bytes.</summary>
    public void CopyBgra32To(Span<byte> destination, int stride = 0)
    {
        if (Width > int.MaxValue / 4)
            throw new ArgumentOutOfRangeException(nameof(destination), "A BGRA row exceeds the span limit.");

        stride = CheckStride(stride, Width * 4, Height, destination.Length, nameof(destination));
        for (var y = 0; y < Height; y++)
        {
            var source = Row(y);
            var target = destination.Slice(y * stride, Width * 4);
            for (var x = 0; x < Width; x++)
            {
                target[4 * x] = source[3 * x + 2];
                target[4 * x + 1] = source[3 * x + 1];
                target[4 * x + 2] = source[3 * x];
                target[4 * x + 3] = 255;
            }
        }
    }

    private Span<byte> Row(int y) => _pixels.AsSpan(y * Width * 3, Width * 3);

    private static void CheckSize(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (width > Array.MaxLength / 3 / height)
            throw new ArgumentOutOfRangeException(nameof(width), "The RGB image exceeds the array limit.");
    }

    private static int CheckStride(int stride, int rowBytes, int height, int length, string buffer)
    {
        if (stride == 0)
            stride = rowBytes;
        if (stride < rowBytes)
            throw new ArgumentOutOfRangeException(nameof(stride), "Stride must cover a full row.");
        if ((long)(height - 1) * stride + rowBytes > length)
            throw new ArgumentException("The buffer does not contain all pixel rows.", buffer);
        return stride;
    }
}
