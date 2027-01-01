namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Direction of a mirror operation.</summary>
public enum FlipAxis
{
    /// <summary>Reverse the columns.</summary>
    Horizontal,
    /// <summary>Reverse the rows.</summary>
    Vertical
}

/// <summary>A rotation that preserves individual pixel values.</summary>
public enum QuarterTurn
{
    /// <summary>Rotate 90 degrees clockwise.</summary>
    Clockwise90,
    /// <summary>Rotate 180 degrees.</summary>
    Half,
    /// <summary>Rotate 90 degrees counterclockwise.</summary>
    CounterClockwise90
}

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>Copies a nonempty rectangle inside the image at its original resolution.</summary>
    public Image<TPixel> Crop(PixelRect region) => AsView().Slice(region).ToImage();

    /// <summary>Resamples a rectangle to the source dimensions without sampling beyond its edges.</summary>
    public Image<TPixel> Extract(PixelRect region, Resampler sampler = Resampler.Bilinear)
    {
        region.Validate(Width, Height);
        return Resample(region, Width, Height, sampler);
    }

    /// <summary>Preserves the region in place and fills its exterior.</summary>
    public Image<TPixel> KeepOnly(PixelRect region, TPixel fill = default)
    {
        region.Validate(Width, Height);
        var result = new Image<TPixel>(Width, Height);
        result._pixels.AsSpan().Fill(fill);
        CopyRegionTo(region, result, region.X, region.Y);
        return result;
    }

    /// <summary>Fills the region in place on a copy of the image.</summary>
    public Image<TPixel> MaskOut(PixelRect region, TPixel fill = default)
    {
        region.Validate(Width, Height);
        var result = CopyFrom(Width, Height, _pixels);
        for (var y = region.Y; y < region.Y + region.Height; y++)
            result.Row(y).Slice(region.X, region.Width).Fill(fill);
        return result;
    }

    /// <summary>Mirrors the image horizontally or vertically.</summary>
    public Image<TPixel> Flip(FlipAxis axis)
    {
        if (!Enum.IsDefined(axis))
            throw new ArgumentOutOfRangeException(nameof(axis));

        var result = new Image<TPixel>(Width, Height);
        for (var y = 0; y < Height; y++)
        {
            var row = result.Row(axis == FlipAxis.Vertical ? Height - 1 - y : y);
            GetRow(y).CopyTo(row);
            if (axis == FlipAxis.Horizontal)
                row.Reverse();
        }
        return result;
    }

    /// <summary>Rotates the image by a multiple of 90 degrees without resampling.</summary>
    public Image<TPixel> Rotate(QuarterTurn turn)
    {
        if (!Enum.IsDefined(turn))
            throw new ArgumentOutOfRangeException(nameof(turn));
        if (turn == QuarterTurn.Half)
        {
            var reversed = CopyFrom(Width, Height, _pixels);
            reversed._pixels.AsSpan().Reverse();
            return reversed;
        }

        var clockwise = turn == QuarterTurn.Clockwise90;
        var result = new Image<TPixel>(Height, Width);
        for (var y = 0; y < result.Height; y++)
        {
            var row = result.Row(y);
            var sourceX = clockwise ? y : Width - 1 - y;
            for (var x = 0; x < row.Length; x++)
                row[x] = GetRow(clockwise ? Height - 1 - x : x)[sourceX];
        }
        return result;
    }

    private void CopyRegionTo(PixelRect region, Image<TPixel> target, int x, int y)
    {
        for (var i = 0; i < region.Height; i++)
            GetRow(region.Y + i).Slice(region.X, region.Width).CopyTo(target.Row(y + i)[x..]);
    }
}
