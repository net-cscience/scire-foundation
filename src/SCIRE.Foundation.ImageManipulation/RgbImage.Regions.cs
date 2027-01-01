namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class RgbImage
{
    /// <summary>Copies a rectangle without resampling.</summary>
    public RgbImage Crop(PixelRect region) => new(Image.Crop(region));

    /// <summary>Resamples the region to the original image dimensions.</summary>
    public RgbImage Extract(PixelRect region) => new(Image.Extract(region));

    /// <summary>Preserves the rectangle in place and fills its exterior.</summary>
    public RgbImage KeepOnly(PixelRect region, Rgb24 fill = default) => new(Image.KeepOnly(region, fill));

    /// <summary>Replaces the rectangle with a solid color.</summary>
    public RgbImage MaskOut(PixelRect region, Rgb24 fill = default) => new(Image.MaskOut(region, fill));
}
