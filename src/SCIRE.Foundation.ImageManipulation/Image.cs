using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Provides row access without assuming contiguous storage or ownership.</summary>
public interface IReadOnlyImage<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Width in pixels.</summary>
    int Width { get; }

    /// <summary>Height in pixels.</summary>
    int Height { get; }

    /// <summary>Returns exactly one row of pixels, excluding any padding.</summary>
    ReadOnlySpan<TPixel> GetRow(int y);
}

/// <summary>An immutable, top-down image with owned, packed storage. No-op transforms may return this instance.</summary>
public sealed partial class Image<TPixel> : IReadOnlyImage<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    private readonly TPixel[] _pixels;

    private Image(int width, int height)
    {
        ImageBuffer.CheckSize<TPixel>(width, height);
        Width = width;
        Height = height;
        _pixels = new TPixel[width * height];
    }

    /// <inheritdoc/>
    public int Width { get; }

    /// <inheritdoc/>
    public int Height { get; }

    /// <summary>All pixels in row-major order.</summary>
    public ReadOnlySpan<TPixel> Pixels => _pixels;

    /// <summary>Packed bytes in the pixel type's declared order.</summary>
    public ReadOnlySpan<byte> PixelBytes => MemoryMarshal.AsBytes(Pixels);

    /// <summary>Copies raw pixels. Byte stride zero means tightly packed.</summary>
    public static Image<TPixel> FromBytes(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0) =>
        new ImageView<TPixel>(width, height, pixels, stride).ToImage();

    /// <summary>Copies the first width × height packed pixels.</summary>
    public static Image<TPixel> CopyFrom(int width, int height, ReadOnlySpan<TPixel> pixels)
    {
        ImageBuffer.CheckSize<TPixel>(width, height);
        if (pixels.Length < width * height)
            throw new ArgumentException("The buffer does not contain all pixels.", nameof(pixels));
        var result = new Image<TPixel>(width, height);
        pixels[..result._pixels.Length].CopyTo(result._pixels);
        return result;
    }

    /// <summary>Initializes zeroed storage in one synchronous callback before making the image readable.</summary>
    public static Image<TPixel> Create(int width, int height, Action<Span<TPixel>> initialize)
    {
        ArgumentNullException.ThrowIfNull(initialize);
        var image = new Image<TPixel>(width, height);
        initialize(image._pixels);
        return image;
    }

    /// <inheritdoc/>
    public ReadOnlySpan<TPixel> GetRow(int y)
    {
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        return Row(y);
    }

    /// <summary>Views owned storage without copying.</summary>
    public ImageView<TPixel> AsView() => new(Width, Height, PixelBytes);

    /// <summary>Copies packed rows, preserving output padding and any trailing bytes.</summary>
    public void CopyBytesTo(Span<byte> destination, int stride = 0)
    {
        var rowBytes = Width * Unsafe.SizeOf<TPixel>();
        stride = ImageBuffer.CheckStride(rowBytes, Height, stride, destination.Length, nameof(destination));
        if (stride == rowBytes)
        {
            PixelBytes.CopyTo(destination);
            return;
        }

        for (var y = 0; y < Height; y++)
            MemoryMarshal.AsBytes(GetRow(y)).CopyTo(destination[(y * stride)..]);
    }

    /// <summary>Converts straight RGBA at source precision. Opaque target types ignore alpha.</summary>
    public Image<TTarget> ConvertTo<TTarget>() where TTarget : unmanaged, IPixel<TTarget>
    {
        if (this is Image<TTarget> same)
            return same;

        var result = new Image<TTarget>(Width, Height);
        for (var i = 0; i < _pixels.Length; i++)
            result._pixels[i] = PixelMath.IsBytePixel<TPixel>()
                ? TTarget.FromRgba32(_pixels[i].ToRgba32())
                : TTarget.FromVector4(_pixels[i].ToVector4());
        return result;
    }

    /// <summary>Blends straight alpha over the specified opaque color before quantizing to RGB24.</summary>
    public Image<Rgb24> CompositeOver(Rgb24 background)
    {
        if (this is Image<Rgb24> opaque)
            return opaque;

        var result = new Image<Rgb24>(Width, Height);
        var matte = background.ToVector4();
        for (var i = 0; i < _pixels.Length; i++)
        {
            if (PixelMath.IsBytePixel<TPixel>())
                result._pixels[i] = _pixels[i].ToRgba32().CompositeOver(background);
            else
            {
                var source = _pixels[i].ToVector4();
                result._pixels[i] = Rgb24.FromVector4(Vector4.Lerp(matte, source, source.W));
            }
        }
        return result;
    }

    internal static Image<TPixel> CopyView(ImageView<TPixel> view)
    {
        var result = new Image<TPixel>(view.Width, view.Height);
        for (var y = 0; y < view.Height; y++)
            view.GetRow(y).CopyTo(result.Row(y));
        return result;
    }

    private Span<TPixel> Row(int y) => _pixels.AsSpan(y * Width, Width);
}
