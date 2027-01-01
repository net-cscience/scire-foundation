using ImageMagick;
using SCIRE.Foundation.ImageManipulation.Magick;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class NativeProcessingTests
{
    [Fact]
    public void QuantizationLimitsTheOutputPaletteAndPreservesTheSource()
    {
        var source = Image<Rgba32>.Create(16, 16, pixels =>
        {
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Rgba32((byte)i, (byte)i, (byte)i, 255);
        });
        var result = source.ApplyMagick(frame =>
        {
            frame.Equalize(Channels.RGB);
            frame.Quantize(new QuantizeSettings { Colors = 4, DitherMethod = DitherMethod.FloydSteinberg });
        });

        Assert.InRange(result.Pixels.ToArray().Distinct().Count(), 2, 4);
        Assert.Equal(256, source.Pixels.ToArray().Distinct().Count());
    }

    [Fact]
    public void DilationExpandsTheBrightAreaWithoutChangingTheCanvas()
    {
        var source = Image<Rgba32>.Create(7, 7, pixels =>
        {
            pixels.Fill(new Rgba32(0, 0, 0, 255));
            pixels[24] = new Rgba32(255, 255, 255, 255);
        });
        var result = source.ApplyMagick(frame => frame.Morphology(new MorphologySettings
        {
            Method = MorphologyMethod.Dilate,
            Kernel = Kernel.Square,
            KernelArguments = "1",
            Channels = Channels.RGB,
            Iterations = 1
        }));

        Assert.Equal((7, 7), (result.Width, result.Height));
        Assert.Equal(9, result.Pixels.ToArray().Count(pixel => pixel.R == 255));
        Assert.Equal(1, source.Pixels.ToArray().Count(pixel => pixel.R == 255));
    }
}
