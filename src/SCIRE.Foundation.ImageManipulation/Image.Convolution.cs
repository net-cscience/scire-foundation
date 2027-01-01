using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation;

public sealed partial class Image<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    /// <summary>
    /// Convolves straight RGB with a finite row-major kernel of positive odd dimensions.
    /// The kernel is reversed on both axes without normalization. Borders repeat the nearest
    /// pixel and the center pixel supplies alpha, including for signed and zero-sum kernels.
    /// </summary>
    public Image<TPixel> Convolve(ReadOnlySpan<float> kernel, int width, int height)
    {
        if (width <= 0 || width % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0 || height % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        if ((long)width * height != kernel.Length)
            throw new ArgumentException("Kernel length must equal width times height.", nameof(kernel));
        foreach (var weight in kernel)
            if (!float.IsFinite(weight))
                throw new ArgumentException("Kernel weights must be finite.", nameof(kernel));

        var result = new Image<TPixel>(Width, Height);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var sum = Vector4.Zero;
            int index = kernel.Length;
            for (int j = 0; j < height; j++)
            {
                var row = GetRow(ClampIndex(y, j - height / 2, Height));
                for (int i = 0; i < width; i++)
                    sum += row[ClampIndex(x, i - width / 2, Width)].ToVector4() * kernel[--index];
            }
            sum.W = Row(y)[x].ToVector4().W;
            result.Row(y)[x] = TPixel.FromVector4(sum);
        }
        return result;
    }

    /// <summary>Blurs premultiplied color and alpha with a uniform square of side 2 × radius + 1.</summary>
    public Image<TPixel> BoxBlur(int radius)
    {
        if (radius < 0 || radius > MaxFilterRadius)
            throw new ArgumentOutOfRangeException(nameof(radius));
        if (radius == 0)
            return this;
        var weights = new float[2 * radius + 1];
        Array.Fill(weights, 1f / weights.Length);
        return FilterSeparable(weights, null);
    }

    /// <summary>Blurs premultiplied color and alpha with a Gaussian truncated at three standard deviations.</summary>
    public Image<TPixel> GaussianBlur(float sigma) => FilterSeparable(GaussianWeights(sigma), null);

    /// <summary>Applies a Gaussian unsharp mask to straight RGB and preserves the original alpha.</summary>
    public Image<TPixel> GaussianSharpen(float sigma, float amount = 1)
    {
        if (!float.IsFinite(amount) || amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        var weights = GaussianWeights(sigma);
        return amount == 0 ? this : FilterSeparable(weights, amount);
    }

    /// <summary>
    /// Computes the Sobel magnitude of premultiplied BT.601 luma with repeated borders.
    /// An axis-aligned unit step yields unit intensity. Output retains the center alpha.
    /// </summary>
    public Image<TPixel> DetectEdges()
    {
        var result = new Image<TPixel>(Width, Height);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            double gx = 0, gy = 0;
            for (int i = -1; i <= 1; i++)
            {
                int weight = i == 0 ? 2 : 1;
                gx += weight * (LumaAt(x + 1, y + i) - LumaAt(x - 1, y + i));
                gy += weight * (LumaAt(x + i, y + 1) - LumaAt(x + i, y - 1));
            }
            float value = (float)(Math.Sqrt(gx * gx + gy * gy) / 4);
            result.Row(y)[x] = TPixel.FromVector4(new Vector4(value, value, value, Row(y)[x].ToVector4().W));
        }
        return result;
    }

    private double LumaAt(int x, int y)
    {
        var color = Row(Math.Clamp(y, 0, Height - 1))[Math.Clamp(x, 0, Width - 1)].ToVector4();
        return PixelMath.Luma(color) * color.W;
    }

    private static int MaxFilterRadius => (Array.MaxLength / sizeof(float) - 1) / 2;

    private static int ClampIndex(int index, int offset, int length) =>
        (int)Math.Clamp((long)index + offset, 0, length - 1);

    private static float[] GaussianWeights(float sigma)
    {
        double extent = Math.Ceiling(3d * sigma);
        if (!float.IsFinite(sigma) || sigma <= 0 || extent > MaxFilterRadius)
            throw new ArgumentOutOfRangeException(nameof(sigma));
        int radius = (int)extent;
        var weights = new float[2 * radius + 1];
        double sum = 0;
        for (int i = -radius; i <= radius; i++)
        {
            double distance = i / (double)sigma;
            float weight = (float)Math.Exp(-0.5 * distance * distance);
            weights[i + radius] = weight;
            sum += weight;
        }
        for (int i = 0; i < weights.Length; i++)
            weights[i] = (float)(weights[i] / sum);
        return weights;
    }

    private Image<TPixel> FilterSeparable(ReadOnlySpan<float> weights, float? sharpen)
    {
        // Keep the horizontal pass in floating-point premultiplied form until both passes finish.
        ImageBuffer.CheckSize<Vector4>(Width, Height);
        var horizontal = new Vector4[_pixels.Length];
        int radius = weights.Length / 2;
        for (int y = 0; y < Height; y++)
        {
            var row = GetRow(y);
            for (int x = 0; x < Width; x++)
            {
                var sum = Vector4.Zero;
                for (int i = 0; i < weights.Length; i++)
                {
                    var sample = row[ClampIndex(x, i - radius, Width)].ToVector4();
                    float alpha = sample.W;
                    sample.W = 1;
                    sum += sample * (alpha * weights[i]);
                }
                horizontal[y * Width + x] = sum;
            }
        }

        var result = new Image<TPixel>(Width, Height);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var sum = Vector4.Zero;
            for (int i = 0; i < weights.Length; i++)
                sum += horizontal[ClampIndex(y, i - radius, Height) * Width + x] * weights[i];

            var color = sum.W == 0 ? Vector4.Zero : sum / sum.W;
            color.W = sum.W;
            if (sharpen is float amount)
            {
                var source = Row(y)[x].ToVector4();
                color = source + amount * (source - color);
                color.W = source.W;
            }
            result.Row(y)[x] = TPixel.FromVector4(color);
        }
        return result;
    }
}
