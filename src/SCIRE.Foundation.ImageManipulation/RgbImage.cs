using System.Runtime.InteropServices;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Convenience API for callers using packed RGB24 bytes. The typed image owns the same storage.</summary>
public sealed partial class RgbImage
{
    /// <summary>Wraps a typed image without copying.</summary>
    public RgbImage(Image<Rgb24> image) => Image = image ?? throw new ArgumentNullException(nameof(image));

    /// <summary>The underlying typed raster.</summary>
    public Image<Rgb24> Image { get; }

    /// <summary>Width in pixels.</summary>
    public int Width => Image.Width;

    /// <summary>Height in pixels.</summary>
    public int Height => Image.Height;

    /// <summary>Packed, row-major RGB bytes.</summary>
    public ReadOnlySpan<byte> Pixels => Image.PixelBytes;

    /// <summary>Returns the packed RGB bytes of a single row.</summary>
    public ReadOnlySpan<byte> GetRow(int y) => MemoryMarshal.AsBytes(Image.GetRow(y));

    /// <summary>Copies RGB24 input. Zero stride selects packed rows.</summary>
    public static RgbImage FromRgb24(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0) =>
        new(Image<Rgb24>.FromBytes(width, height, pixels, stride));

    /// <summary>Copies BGRA color channels and ignores alpha. Stride is in bytes.</summary>
    public static RgbImage FromBgra32(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
    {
        var input = new ImageView<Bgra32>(width, height, pixels, stride);
        return new RgbImage(Image<Rgb24>.ConvertFrom(input));
    }

    /// <summary>Writes opaque BGRA directly into the supplied buffer, preserving any padding.</summary>
    public void CopyBgra32To(Span<byte> destination, int stride = 0)
    {
        ImageBuffer.CheckSize<Bgra32>(Width, Height);
        stride = ImageBuffer.CheckStride(Width * 4, Height, stride, destination.Length, nameof(destination));
        for (var y = 0; y < Height; y++)
        {
            var row = Image.GetRow(y);
            var output = MemoryMarshal.Cast<byte, Bgra32>(destination.Slice(y * stride, Width * 4));
            for (var x = 0; x < Width; x++)
                output[x] = Bgra32.FromRgba32(row[x].ToRgba32());
        }
    }
}
