using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Resize to the exact dimensions, allowing a change of aspect ratio.</summary>
public sealed record Stretch(int Width, int Height);

/// <summary>Reduce proportionally to fit within the bounds, without enlargement.</summary>
public sealed record Fit(int MaxWidth, int MaxHeight);

/// <summary>Scale proportionally up or down and center on a fixed canvas.</summary>
public sealed record Pad(int Width, int Height);

/// <summary>Scale proportionally to the specified width.</summary>
public sealed record FixedWidth(int Width);

/// <summary>A resize request with one sizing policy.</summary>
public union ResizeTarget(Stretch, Fit, Pad, FixedWidth);

/// <summary>Pixel-center sampling rule.</summary>
public enum Resampler
{
    /// <summary>Select the closest source pixel, resolving ties to the right or below.</summary>
    Nearest,
    /// <summary>Blend adjacent colors in premultiplied alpha and return straight alpha.</summary>
    Bilinear
}

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Resizes the image. Only padded canvases use the fill color.</summary>
    public Image<TPixel> Resize(ResizeTarget target, Resampler sampler = Resampler.Bilinear, TPixel fill = default)
    {
        var source = new PixelRect(0, 0, Width, Height);
        switch (target)
        {
            case Stretch stretch:
                return Resample(source, stretch.Width, stretch.Height, sampler);
            case FixedWidth fixedWidth:
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedWidth.Width);
                return Resample(source, fixedWidth.Width, Scale(Height, fixedWidth.Width, Width), sampler);
            case Fit fit:
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fit.MaxWidth);
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fit.MaxHeight);
                var (width, height) = FitSize(Math.Min(Width, fit.MaxWidth), Math.Min(Height, fit.MaxHeight));
                return Resample(source, width, height, sampler);
            case Pad pad:
                return Resample(source, pad.Width, pad.Height, sampler, pad: true, fill: fill);
            default:
                throw new ArgumentException("A resize target is required.", nameof(target));
        }
    }

    private (int Width, int Height) FitSize(int width, int height) =>
        (long)width * Height <= (long)height * Width
            ? (width, Scale(Height, width, Width))
            : (Scale(Width, height, Height), height);

    private static int Scale(int length, int numerator, int denominator)
    {
        var value = ((long)length * numerator + denominator / 2) / denominator;
        if (value > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(numerator), "Scaled dimension exceeds the integer limit.");
        return Math.Max(1, (int)value);
    }

    private Image<TPixel> Resample(PixelRect source, int width, int height, Resampler sampler,
        bool pad = false, TPixel fill = default)
    {
        if (!Enum.IsDefined(sampler))
            throw new ArgumentOutOfRangeException(nameof(sampler));
        if (width == Width && height == Height && source.Width == Width && source.Height == Height)
            return this;

        var result = new Image<TPixel>(width, height);
        var (w, h) = pad ? FitSize(width, height) : (width, height);
        var area = new PixelRect((width - w) / 2, (height - h) / 2, w, h);
        if (w != width || h != height)
            result._pixels.AsSpan().Fill(fill);

        if (w == source.Width && h == source.Height)
            CopyRegionTo(source, result, area.X, area.Y);
        else if (sampler == Resampler.Nearest)
            NearestInto(source, result, area);
        else
            BilinearInto(source, result, area);
        return result;
    }

    private void NearestInto(PixelRect source, Image<TPixel> target, PixelRect area)
    {
        for (var y = 0; y < area.Height; y++)
        {
            var sy = (int)((2L * y + 1) * source.Height / (2L * area.Height));
            var input = GetRow(source.Y + sy).Slice(source.X, source.Width);
            var output = target.Row(area.Y + y).Slice(area.X, area.Width);
            for (var x = 0; x < area.Width; x++)
                output[x] = input[(int)((2L * x + 1) * source.Width / (2L * area.Width))];
        }
    }

    private void BilinearInto(PixelRect source, Image<TPixel> target, PixelRect area)
    {
        // Integer weights preserve exact half-byte ties. Their product is bounded by
        // four times the allocated pixel count, so weighted color sums fit in Int64.
        var dx = 2L * area.Width;
        var dy = 2L * area.Height;
        for (var y = 0; y < area.Height; y++)
        {
            var (y0, y1, fy) = Sample(y, source.Height, dy);
            var top = GetRow(source.Y + y0).Slice(source.X, source.Width);
            var bottom = GetRow(source.Y + y1).Slice(source.X, source.Width);
            var output = target.Row(area.Y + y).Slice(area.X, area.Width);
            for (var x = 0; x < area.Width; x++)
            {
                var (x0, x1, fx) = Sample(x, source.Width, dx);
                output[x] = PixelMath.IsBytePixel<TPixel>()
                    ? Blend(top[x0].ToRgba32(), top[x1].ToRgba32(), bottom[x0].ToRgba32(), bottom[x1].ToRgba32(),
                        dx, dy, fx, fy)
                    : BlendVector(top[x0], top[x1], bottom[x0], bottom[x1], (float)fx / dx, (float)fy / dy);
            }
        }
    }

    private static (int Lower, int Upper, long Fraction) Sample(int index, int length, long denominator)
    {
        // Source coordinate = (index + 0.5) * sourceLength / targetLength - 0.5.
        var position = Math.Clamp((2L * index + 1) * length - denominator / 2, 0L, (length - 1) * denominator);
        var lower = (int)(position / denominator);
        return (lower, Math.Min(lower + 1, length - 1), position % denominator);
    }

    private static TPixel BlendVector(TPixel a, TPixel b, TPixel c, TPixel d, float x, float y)
    {
        static Vector4 Premultiply(Vector4 v) => new(v.X * v.W, v.Y * v.W, v.Z * v.W, v.W);
        var top = Vector4.Lerp(Premultiply(a.ToVector4()), Premultiply(b.ToVector4()), x);
        var bottom = Vector4.Lerp(Premultiply(c.ToVector4()), Premultiply(d.ToVector4()), x);
        var v = Vector4.Lerp(top, bottom, y);
        return TPixel.FromVector4(v.W == 0 ? default : new Vector4(v.X / v.W, v.Y / v.W, v.Z / v.W, v.W));
    }

    private static TPixel Blend(Rgba32 a, Rgba32 b, Rgba32 c, Rgba32 d, long dx, long dy, long fx, long fy)
    {
        var wa = (dx - fx) * (dy - fy) * a.A;
        var wb = fx * (dy - fy) * b.A;
        var wc = (dx - fx) * fy * c.A;
        var wd = fx * fy * d.A;
        var alpha = wa + wb + wc + wd;
        if (alpha == 0)
            return TPixel.FromRgba32(default);

        byte Channel(byte p, byte q, byte r, byte s) =>
            (byte)((wa * p + wb * q + wc * r + wd * s + alpha / 2) / alpha);

        var coverage = dx * dy;
        return TPixel.FromRgba32(new Rgba32(Channel(a.R, b.R, c.R, d.R), Channel(a.G, b.G, c.G, d.G),
            Channel(a.B, b.B, c.B, d.B), (byte)((alpha + coverage / 2) / coverage)));
    }
}
