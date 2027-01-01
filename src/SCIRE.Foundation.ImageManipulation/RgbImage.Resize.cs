namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class RgbImage
{
    /// <summary>Resizes to an exact size using bilinear sampling.</summary>
    public RgbImage Resize(int width, int height) => new(Image.Resize(new Stretch(width, height)));

    /// <summary>Scales proportionally to a fixed width.</summary>
    public RgbImage ResizeToWidth(int width) => new(Image.Resize(new FixedWidth(width)));

    /// <summary>Fits within the requested bounds without enlargement.</summary>
    public RgbImage FitWithin(int maxWidth, int maxHeight) => new(Image.Resize(new Fit(maxWidth, maxHeight)));

    /// <summary>Scales proportionally and centers on a padded canvas.</summary>
    public RgbImage PadTo(int width, int height, Rgb24 fill = default) =>
        new(Image.Resize(new Pad(width, height), fill: fill));
}
