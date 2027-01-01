using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Multiplies RGB channels by a nonnegative finite factor, preserving alpha.</summary>
    public Image<TPixel> Brightness(float factor) =>
        Adjust(factor, static (p, f) => new Vector4(p.X * f, p.Y * f, p.Z * f, p.W));

    /// <summary>Scales RGB differences from middle gray (0.5) by a nonnegative finite factor.</summary>
    public Image<TPixel> Contrast(float factor) =>
        Adjust(factor, static (p, f) => ScaleFrom(p, 0.5f, f));

    /// <summary>Scales RGB differences from BT.601 luma by a nonnegative finite factor.</summary>
    public Image<TPixel> Saturate(float factor) =>
        Adjust(factor, static (p, f) => ScaleFrom(p, (float)PixelMath.Luma(p), f));

    /// <summary>Multiplies alpha by a factor in [0, 1]. Opaque formats discard the new alpha.</summary>
    public Image<TPixel> Opacity(float factor)
    {
        if (factor is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(factor));
        return Adjust(factor, static (p, f) => new Vector4(p.X, p.Y, p.Z, p.W * f));
    }

    /// <summary>Subtracts each RGB component from one and preserves alpha.</summary>
    public Image<TPixel> Invert() => MapColors(0, static (p, _) => new Vector4(1 - p.X, 1 - p.Y, 1 - p.Z, p.W));

    /// <summary>Replaces RGB with BT.601 luma and preserves alpha.</summary>
    public Image<TPixel> Grayscale() => Saturate(0);

    /// <summary>Maps BT.601 luma at or above the threshold in [0, 1] to white, and lower values to black.</summary>
    public Image<TPixel> BinaryThreshold(float threshold)
    {
        if (threshold is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(threshold));
        return MapColors(threshold, static (p, t) =>
            new Vector4(new Vector3((float)PixelMath.Luma(p) >= t ? 1 : 0), p.W));
    }

    /// <summary>Fills each clipped square block with its center pixel, choosing right and below on ties.</summary>
    public Image<TPixel> Pixelate(int blockSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(blockSize);
        if (blockSize == 1)
            return this;

        var result = new Image<TPixel>(Width, Height);
        for (var y = 0; y < Height;)
        {
            var h = Math.Min(blockSize, Height - y);
            var samples = GetRow(y + h / 2);
            var row = result.Row(y);
            for (var x = 0; x < Width;)
            {
                var w = Math.Min(blockSize, Width - x);
                row.Slice(x, w).Fill(samples[x + w / 2]);
                x += w;
            }
            for (var offset = 1; offset < h; offset++)
                row.CopyTo(result.Row(y + offset));
            y += h;
        }
        return result;
    }

    /// <summary>Composites the foreground over this image at (x, y), clipping to the canvas. Opacity is in [0, 1].</summary>
    public Image<TPixel> DrawImage(Image<TPixel> foreground, int x, int y, float opacity = 1)
    {
        ArgumentNullException.ThrowIfNull(foreground);
        if (opacity is not (>= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(opacity));

        var left = Math.Max(0, x);
        var top = Math.Max(0, y);
        var right = (int)Math.Min(Width, (long)x + foreground.Width);
        var bottom = (int)Math.Min(Height, (long)y + foreground.Height);
        if (opacity == 0 || left >= right || top >= bottom)
            return this;

        var result = CopyFrom(Width, Height, _pixels);
        for (var row = top; row < bottom; row++)
        {
            var input = foreground.GetRow(row - y);
            var output = result.Row(row);
            for (var column = left; column < right; column++)
            {
                var pixel = input[column - x];
                var source = pixel.ToVector4();
                var coverage = Math.Clamp((double)source.W, 0, 1) * opacity;
                if (coverage <= 0)
                    continue;
                if (coverage == 1 && source.W == 1)
                {
                    output[column] = pixel;
                    continue;
                }

                var backdrop = output[column].ToVector4();
                var remaining = Math.Clamp((double)backdrop.W, 0, 1) * (1 - coverage);
                if (remaining == 0)
                {
                    source.W = (float)coverage;
                    output[column] = TPixel.FromVector4(source);
                    continue;
                }
                var alpha = coverage + remaining;
                float Mix(float a, float b) => (float)((a * coverage + b * remaining) / alpha);
                output[column] = TPixel.FromVector4(new Vector4(Mix(source.X, backdrop.X), Mix(source.Y, backdrop.Y),
                    Mix(source.Z, backdrop.Z), (float)alpha));
            }
        }
        return result;
    }

    private static Vector4 ScaleFrom(Vector4 p, float center, float factor) =>
        new(center + (p.X - center) * factor, center + (p.Y - center) * factor, center + (p.Z - center) * factor, p.W);

    private Image<TPixel> Adjust(float factor, Func<Vector4, float, Vector4> operation)
    {
        if (!float.IsFinite(factor) || factor < 0)
            throw new ArgumentOutOfRangeException(nameof(factor));
        return factor == 1 ? this : MapColors(factor, operation);
    }

    private Image<TPixel> MapColors(float argument, Func<Vector4, float, Vector4> operation)
    {
        var result = new Image<TPixel>(Width, Height);
        for (var i = 0; i < _pixels.Length; i++)
            result._pixels[i] = TPixel.FromVector4(operation(_pixels[i].ToVector4(), argument));
        return result;
    }
}
