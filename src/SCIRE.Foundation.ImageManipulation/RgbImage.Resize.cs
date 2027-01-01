namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class RgbImage
{
    /// <summary>Resizes to an exact size using bilinear interpolation at pixel centers.</summary>
    public RgbImage Resize(int width, int height) => Resample(new PixelRect(0, 0, Width, Height), width, height);

    /// <summary>Resizes proportionally to a fixed width, rounding height to the nearest pixel.</summary>
    public RgbImage ResizeToWidth(int width)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        return Resize(width, Scale(Height, width, Width));
    }

    /// <summary>Fits inside the given bounds without padding or upscaling.</summary>
    public RgbImage FitWithin(int maxWidth, int maxHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHeight);
        if (Width <= maxWidth && Height <= maxHeight)
            return this;

        var (width, height) = FitSize(maxWidth, maxHeight);
        return Resize(width, height);
    }

    /// <summary>
    /// Scales proportionally up or down and centers on a fixed canvas.
    /// An odd spare pixel is placed on the right or bottom.
    /// </summary>
    public RgbImage PadTo(int width, int height, Rgb24 fill = default)
    {
        CheckSize(width, height);
        var (w, h) = FitSize(width, height);
        if (w == width && h == height)
            return Resize(w, h);

        var target = new RgbImage(width, height);
        if (fill != default)
            Fill(target._pixels, fill);
        var area = new PixelRect((width - w) / 2, (height - h) / 2, w, h);
        ResampleInto(new PixelRect(0, 0, Width, Height), target, area);
        return target;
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

    private RgbImage Resample(PixelRect source, int width, int height)
    {
        if (width == Width && height == Height && source.Width == Width && source.Height == Height)
            return this;

        var result = new RgbImage(width, height);
        ResampleInto(source, result, new PixelRect(0, 0, width, height));
        return result;
    }

    private void ResampleInto(PixelRect source, RgbImage target, PixelRect area)
    {
        if (source.Width == area.Width && source.Height == area.Height)
        {
            CopyRegionTo(source, target, area.X, area.Y);
            return;
        }

        var scaleX = (double)source.Width / area.Width;
        var scaleY = (double)source.Height / area.Height;
        for (var y = 0; y < area.Height; y++)
        {
            // Clamp to the crop edges so neighboring regions never bleed into the result.
            var sy = Math.Clamp((y + 0.5) * scaleY - 0.5, 0, source.Height - 1);
            var y0 = (int)sy;
            var fy = sy - y0;
            var top = Row(source.Y + y0);
            var bottom = Row(source.Y + Math.Min(y0 + 1, source.Height - 1));
            var output = target.Row(area.Y + y)[(area.X * 3)..];

            for (var x = 0; x < area.Width; x++)
            {
                var sx = Math.Clamp((x + 0.5) * scaleX - 0.5, 0, source.Width - 1);
                var x0 = (int)sx;
                var fx = sx - x0;
                var left = (source.X + x0) * 3;
                var right = (source.X + Math.Min(x0 + 1, source.Width - 1)) * 3;
                for (var c = 0; c < 3; c++)
                {
                    var a = top[left + c] + fx * (top[right + c] - top[left + c]);
                    var b = bottom[left + c] + fx * (bottom[right + c] - bottom[left + c]);
                    output[3 * x + c] = (byte)(a + fy * (b - a) + 0.5);
                }
            }
        }
    }
}
