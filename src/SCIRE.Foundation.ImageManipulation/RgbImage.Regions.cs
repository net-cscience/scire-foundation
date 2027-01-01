namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class RgbImage
{
    /// <summary>Copies a nonempty rectangle fully contained in the image, without resampling.</summary>
    public RgbImage Crop(PixelRect region)
    {
        CheckRegion(region);
        var crop = new RgbImage(region.Width, region.Height);
        CopyRegionTo(region, crop, 0, 0);
        return crop;
    }

    /// <summary>Resamples a crop to the source dimensions in one pass with bilinear interpolation.</summary>
    public RgbImage Extract(PixelRect region)
    {
        CheckRegion(region);
        return Resample(region, Width, Height);
    }

    /// <summary>Keeps the region in place and fills the rest of the frame.</summary>
    public RgbImage KeepOnly(PixelRect region, Rgb24 fill = default)
    {
        CheckRegion(region);
        var result = new RgbImage(Width, Height);
        if (fill != default)
            Fill(result._pixels, fill);
        CopyRegionTo(region, result, region.X, region.Y);
        return result;
    }

    /// <summary>Replaces the region with a solid color and preserves all other pixels.</summary>
    public RgbImage MaskOut(PixelRect region, Rgb24 fill = default)
    {
        CheckRegion(region);
        var result = FromRgb24(Width, Height, _pixels);
        for (var y = region.Y; y < region.Y + region.Height; y++)
            Fill(result.Row(y).Slice(region.X * 3, region.Width * 3), fill);
        return result;
    }

    private void CopyRegionTo(PixelRect region, RgbImage target, int x, int y)
    {
        for (var i = 0; i < region.Height; i++)
            Row(region.Y + i).Slice(region.X * 3, region.Width * 3).CopyTo(target.Row(y + i)[(x * 3)..]);
    }

    private void CheckRegion(PixelRect region)
    {
        if (region.X < 0 || region.Y < 0 || region.Width <= 0 || region.Height <= 0 ||
            region.X > Width - region.Width || region.Y > Height - region.Height)
            throw new ArgumentOutOfRangeException(nameof(region), "Expected a nonempty rectangle inside the image.");
    }

    private static void Fill(Span<byte> pixels, Rgb24 color)
    {
        if (color.R == color.G && color.G == color.B)
        {
            pixels.Fill(color.R);
            return;
        }

        for (var i = 0; i < pixels.Length; i += 3)
        {
            pixels[i] = color.R;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.B;
        }
    }
}
