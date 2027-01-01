using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>A top-left pixel origin and size. Right and bottom edges are exclusive.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    internal void Validate(int width, int height)
    {
        if (X < 0 || Y < 0 || Width <= 0 || Height <= 0 || X > width - Width || Y > height - Height)
            throw new ArgumentOutOfRangeException("region", "Expected a nonempty rectangle inside the image.");
    }
}

/// <summary>
/// Borrows top-down pixels for synchronous access. The caller keeps the source alive and stable.
/// Use <see cref="ToImage"/> before recycling a decoder buffer or crossing an asynchronous boundary.
/// </summary>
public readonly ref struct ImageView<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    private readonly ReadOnlySpan<byte> _bytes;

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>Byte offset from one row start to the next, including padding.</summary>
    public int Stride { get; }

    /// <summary>Borrows the specified buffer. Zero stride selects packed rows.</summary>
    public ImageView(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
    {
        ImageBuffer.CheckSize<TPixel>(width, height);
        Stride = ImageBuffer.CheckStride(width * Unsafe.SizeOf<TPixel>(), height, stride, pixels.Length, nameof(pixels));
        Width = width;
        Height = height;
        _bytes = pixels;
    }

    /// <summary>Returns the pixels of a row without its padding.</summary>
    public ReadOnlySpan<TPixel> GetRow(int y)
    {
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        return MemoryMarshal.Cast<byte, TPixel>(_bytes.Slice(y * Stride, Width * Unsafe.SizeOf<TPixel>()));
    }

    /// <summary>Creates a view of a contained rectangle. The view retains the original row stride.</summary>
    public ImageView<TPixel> Slice(PixelRect region)
    {
        region.Validate(Width, Height);
        var offset = region.Y * Stride + region.X * Unsafe.SizeOf<TPixel>();
        return new ImageView<TPixel>(region.Width, region.Height, _bytes[offset..], Stride);
    }

    /// <summary>Copies this view into a new, tightly packed image.</summary>
    public Image<TPixel> ToImage() => Image<TPixel>.CopyView(this);
}

internal static class ImageBuffer
{
    internal static void CheckSize<TPixel>(int width, int height) where TPixel : unmanaged
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (width > Array.MaxLength / Unsafe.SizeOf<TPixel>() / height)
            throw new ArgumentOutOfRangeException(nameof(width), "The packed image exceeds the byte span limit.");
    }

    internal static int CheckStride(int rowBytes, int height, int stride, int length, string buffer)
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

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    internal static Image<TPixel> ConvertFrom(ImageView<Bgra32> source)
    {
        var result = new Image<TPixel>(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        {
            var row = source.GetRow(y);
            var output = result.Row(y);
            for (var x = 0; x < row.Length; x++)
                output[x] = TPixel.FromRgba32(row[x].ToRgba32());
        }
        return result;
    }
}
