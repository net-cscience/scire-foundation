using System.Numerics;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class PrecisionTests
{
    [Fact]
    public void AllGray16LevelsRoundTripThroughRgbAndFloatStorage()
    {
        var ramp = Image<Gray16>.Create(256, 256, pixels =>
        {
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Gray16((ushort)i);
        });

        var rgb = ramp.ConvertTo<Rgb48>();
        Assert.Equal(new Rgb48(258, 258, 258), rgb.Pixels[258]);
        var restored = rgb.ConvertTo<RgbaVector>().ConvertTo<Gray16>();
        Assert.True(ramp.Pixels.SequenceEqual(restored.Pixels));
    }

    [Fact]
    public void Rgba64RetainsIndependentLowBitsAndStraightAlpha()
    {
        var image = Image<Rgba64>.CopyFrom(2, 1, [new(1, 258, 65432, 32769), new(35, 513, 8193, 0)]);
        var floating = image.ConvertTo<RgbaVector>();
        Assert.Equal(32769 / 65535f, floating.Pixels[0].A);
        Assert.True(image.Pixels.SequenceEqual(floating.ConvertTo<Rgba64>().Pixels));
        Assert.Equal(new Rgb48(35, 513, 8193), image.ConvertTo<Rgb48>().Pixels[1]);
    }

    [Fact]
    public void FloatingPointValuesClampOnlyOnConversionToBoundedChannels()
    {
        var sample = new Vector4(2, -0.5f, 0.25f, 0.5f);
        var image = Image<RgbaVector>.CopyFrom(1, 1, [RgbaVector.FromVector4(sample)]);
        Assert.Equal(sample, image.Pixels[0].ToVector4());
        Assert.Equal(new Rgba64(65535, 0, 16384, 32768), image.ConvertTo<Rgba64>().Pixels[0]);
        Assert.Equal(new Bgra32(64, 0, 255, 128), image.ConvertTo<Bgra32>().Pixels[0]);
    }

    [Fact]
    public void CompositeBlendsBeforeRoundingOrClampingToBytes()
    {
        var high = Image<Rgba64>.CopyFrom(1, 1, [new(258, 257, 256, 32768)]);
        Assert.Equal(new Rgb24(1, 1, 0), high.CompositeOver(default).Pixels[0]);

        var floating = Image<RgbaVector>.CopyFrom(1, 1, [new(2, -0.5f, 0.25f, 0.25f)]);
        Assert.Equal(new Rgb24(128, 0, 16), floating.CompositeOver(default).Pixels[0]);
    }

    [Fact]
    public void ByteConversionsRetainExactLumaRoundingAndFullRangeExpansion()
    {
        var image = Image<Bgra32>.CopyFrom(1, 1, [new(250, 0, 0, 1)]);
        // BT.601 blue contribution is exactly 28.5 byte levels.
        Assert.Equal(new Gray8(29), image.ConvertTo<Gray8>().Pixels[0]);
        Assert.Equal(new Gray16(7325), image.ConvertTo<Gray16>().Pixels[0]);
        var expanded = image.ConvertTo<Rgba64>();
        Assert.Equal(new Rgba64(0, 0, 64250, 257), expanded.Pixels[0]);
        Assert.Equal(image.Pixels[0], expanded.ConvertTo<Bgra32>().Pixels[0]);
    }
}
