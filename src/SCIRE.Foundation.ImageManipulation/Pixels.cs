using System.Numerics;
using System.Runtime.InteropServices;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Defines a packed pixel with straight-alpha RGBA conversions.</summary>
public interface IPixel<TSelf> where TSelf : unmanaged, IPixel<TSelf>
{
    /// <summary>Returns RGBA in nominal [0, 1] units, retaining extended-range floating-point channels.</summary>
    Vector4 ToVector4();

    /// <summary>Converts normalized RGBA, quantizing only when the target has bounded channels.</summary>
    static abstract TSelf FromVector4(Vector4 rgba);

    /// <summary>Returns straight RGBA bytes, using 255 for an opaque pixel's alpha.</summary>
    Rgba32 ToRgba32();

    /// <summary>Converts straight RGBA bytes, dropping alpha for an opaque pixel type.</summary>
    static abstract TSelf FromRgba32(Rgba32 color);
}

/// <summary>Opaque red, green and blue bytes.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Rgb24(byte R, byte G, byte B) : IPixel<Rgb24>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(R / 255f, G / 255f, B / 255f, 1);

    /// <inheritdoc/>
    public static Rgb24 FromVector4(Vector4 rgba) =>
        new(PixelMath.Byte(rgba.X), PixelMath.Byte(rgba.Y), PixelMath.Byte(rgba.Z));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => new(R, G, B, 255);

    /// <inheritdoc/>
    public static Rgb24 FromRgba32(Rgba32 color) => new(color.R, color.G, color.B);
}

/// <summary>Red, green, blue and straight alpha bytes.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Rgba32(byte R, byte G, byte B, byte A) : IPixel<Rgba32>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(R / 255f, G / 255f, B / 255f, A / 255f);

    /// <inheritdoc/>
    public static Rgba32 FromVector4(Vector4 rgba) =>
        new(PixelMath.Byte(rgba.X), PixelMath.Byte(rgba.Y), PixelMath.Byte(rgba.Z), PixelMath.Byte(rgba.W));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => this;

    /// <inheritdoc/>
    public static Rgba32 FromRgba32(Rgba32 color) => color;

    /// <summary>Composites this pixel over an opaque background in stored channel space.</summary>
    public Rgb24 CompositeOver(Rgb24 background) =>
        new(Blend(R, background.R, A), Blend(G, background.G, A), Blend(B, background.B, A));

    private static byte Blend(byte source, byte background, byte alpha) =>
        (byte)((source * alpha + background * (255 - alpha) + 127) / 255);
}

/// <summary>Blue, green, red and straight alpha bytes.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Bgra32(byte B, byte G, byte R, byte A) : IPixel<Bgra32>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => ToRgba32().ToVector4();

    /// <inheritdoc/>
    public static Bgra32 FromVector4(Vector4 rgba) => FromRgba32(Rgba32.FromVector4(rgba));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => new(R, G, B, A);

    /// <inheritdoc/>
    public static Bgra32 FromRgba32(Rgba32 color) => new(color.B, color.G, color.R, color.A);
}

/// <summary>One opaque byte of grayscale intensity, using rounded BT.601 luma for RGB conversion.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Gray8(byte Value) : IPixel<Gray8>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => ToRgba32().ToVector4();

    /// <inheritdoc/>
    public static Gray8 FromVector4(Vector4 rgba) => new(PixelMath.Byte(PixelMath.Luma(rgba)));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => new(Value, Value, Value, 255);

    /// <inheritdoc/>
    public static Gray8 FromRgba32(Rgba32 color) =>
        new((byte)((299 * color.R + 587 * color.G + 114 * color.B + 500) / 1000));
}

/// <summary>Opaque 16-bit grayscale intensity using rounded BT.601 luma.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Gray16(ushort Value) : IPixel<Gray16>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(Value / 65535f, Value / 65535f, Value / 65535f, 1);

    /// <inheritdoc/>
    public static Gray16 FromVector4(Vector4 rgba) => new(PixelMath.UInt16(PixelMath.Luma(rgba)));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => Rgba32.FromVector4(ToVector4());

    /// <inheritdoc/>
    public static Gray16 FromRgba32(Rgba32 color) =>
        new((ushort)(((299 * color.R + 587 * color.G + 114 * color.B) * 257 + 500) / 1000));
}

/// <summary>Opaque RGB with 16 bits per channel in native byte order.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Rgb48(ushort R, ushort G, ushort B) : IPixel<Rgb48>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(R / 65535f, G / 65535f, B / 65535f, 1);

    /// <inheritdoc/>
    public static Rgb48 FromVector4(Vector4 rgba) =>
        new(PixelMath.UInt16(rgba.X), PixelMath.UInt16(rgba.Y), PixelMath.UInt16(rgba.Z));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => Rgba32.FromVector4(ToVector4());

    /// <inheritdoc/>
    public static Rgb48 FromRgba32(Rgba32 color) => FromVector4(color.ToVector4());
}

/// <summary>Straight RGBA with 16 bits per channel in native byte order.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct Rgba64(ushort R, ushort G, ushort B, ushort A) : IPixel<Rgba64>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(R / 65535f, G / 65535f, B / 65535f, A / 65535f);

    /// <inheritdoc/>
    public static Rgba64 FromVector4(Vector4 rgba) =>
        new(PixelMath.UInt16(rgba.X), PixelMath.UInt16(rgba.Y), PixelMath.UInt16(rgba.Z), PixelMath.UInt16(rgba.W));

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => Rgba32.FromVector4(ToVector4());

    /// <inheritdoc/>
    public static Rgba64 FromRgba32(Rgba32 color) => FromVector4(color.ToVector4());
}

/// <summary>Straight RGBA floating-point channels, retaining values outside [0, 1].</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct RgbaVector(float R, float G, float B, float A) : IPixel<RgbaVector>
{
    /// <inheritdoc/>
    public Vector4 ToVector4() => new(R, G, B, A);

    /// <inheritdoc/>
    public static RgbaVector FromVector4(Vector4 rgba) => new(rgba.X, rgba.Y, rgba.Z, rgba.W);

    /// <inheritdoc/>
    public Rgba32 ToRgba32() => Rgba32.FromVector4(ToVector4());

    /// <inheritdoc/>
    public static RgbaVector FromRgba32(Rgba32 color) => FromVector4(color.ToVector4());
}

internal static class PixelMath
{
    // Only these source types are represented exactly by the integer RGBA8 conversion path.
    internal static bool IsBytePixel<T>() => typeof(T) == typeof(Rgb24) || typeof(T) == typeof(Rgba32)
        || typeof(T) == typeof(Bgra32) || typeof(T) == typeof(Gray8);

    internal static double Luma(Vector4 rgba) => (299d * rgba.X + 587d * rgba.Y + 114d * rgba.Z) / 1000;

    internal static byte Byte(double value) => (byte)Quantize(value, byte.MaxValue);
    internal static ushort UInt16(double value) => (ushort)Quantize(value, ushort.MaxValue);

    // Saturate infinities, map NaN to zero and round finite nonnegative channels half up.
    private static int Quantize(double value, int max) =>
        !(value > 0) ? 0 : value >= 1 ? max : (int)(value * max + 0.5);
}
