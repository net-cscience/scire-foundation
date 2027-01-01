using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Storage order of contiguous RGB tensor elements.</summary>
public enum TensorLayout
{
    /// <summary>Three row-major planes in red, green, blue order.</summary>
    Chw,
    /// <summary>Row-major pixels with interleaved red, green and blue values.</summary>
    Hwc
}

/// <summary>Writes RGB model inputs directly into caller-owned storage.</summary>
public static class TensorExtensions
{
    /// <summary>Writes three floats in [0, 1] per pixel, leaving any trailing elements unchanged.</summary>
    public static void CopyToTensor(this Image<Rgb24> image, Span<float> destination, TensorLayout layout) =>
        image.CopyToTensor(destination, layout, Vector3.Zero, Vector3.One);

    /// <summary>
    /// Writes (channel / 255 - mean) / standardDeviation in RGB order.
    /// Each mean must be finite and each standard deviation finite and positive.
    /// </summary>
    public static void CopyToTensor(this Image<Rgb24> image, Span<float> destination, TensorLayout layout,
        Vector3 mean, Vector3 standardDeviation)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (layout is not (TensorLayout.Chw or TensorLayout.Hwc))
            throw new ArgumentOutOfRangeException(nameof(layout));
        if (!IsFinite(mean))
            throw new ArgumentOutOfRangeException(nameof(mean));
        if (!IsFinite(standardDeviation) || standardDeviation.X <= 0 ||
            standardDeviation.Y <= 0 || standardDeviation.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(standardDeviation));

        var pixels = image.Pixels;
        if (pixels.Length > destination.Length / 3)
            throw new ArgumentException("The tensor requires three floats per pixel.", nameof(destination));

        int channelStride = layout == TensorLayout.Chw ? pixels.Length : 1;
        int pixelStride = layout == TensorLayout.Chw ? 1 : 3;
        for (int i = 0; i < pixels.Length; i++)
        {
            var pixel = pixels[i];
            int offset = i * pixelStride;
            destination[offset] = (pixel.R / 255f - mean.X) / standardDeviation.X;
            destination[offset + channelStride] = (pixel.G / 255f - mean.Y) / standardDeviation.Y;
            destination[offset + 2 * channelStride] = (pixel.B / 255f - mean.Z) / standardDeviation.Z;
        }
    }

    private static bool IsFinite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
