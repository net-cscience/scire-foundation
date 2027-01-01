using System.Buffers.Binary;
using SCIRE.Foundation.ImageManipulation.Magick;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class AniTests
{
    private readonly MagickImageCodec _codec = new();

    [Fact]
    public void WritesCursorResourcesAndRoundTripsJiffyDurations()
    {
        Assert.Equal(new CodecCapabilities(true, true, true), _codec.GetCapabilities(ImageFormat.Ani));
        var source = Animation();
        var encoded = _codec.Encode(source, ImageFormat.Ani);
        Assert.True(encoded.AsSpan().StartsWith("RIFF"u8));
        Assert.True(encoded.AsSpan(8).StartsWith("ACONanih"u8));
        Assert.True(encoded.AsSpan(84).StartsWith("icon"u8));
        Assert.Equal(new byte[] { 0, 0, 2, 0 }, encoded.AsSpan(92, 4).ToArray()); // CUR, not ICO

        var frames = Assert.IsType<ImageSequence<Rgba32>>(_codec.Decode(encoded, ImageFormat.Ani).Value).Frames;
        Assert.Equal(2, frames.Count);
        for (int i = 0; i < frames.Count; i++)
        {
            Assert.Equal(source.Frames[i].Image.Pixels[0], frames[i].Image.Pixels[0]);
            Assert.Equal(source.Frames[i].Duration, frames[i].Duration);
        }
    }

    [Fact]
    public void ReadsReorderedStepsWithPaddedChunksAndCountsRepeatedPixels()
    {
        var bytes = Reordered();
        var result = _codec.Decode(bytes, ImageFormat.Ani, new DecodeLimits(12, 3));
        var frames = Assert.IsType<ImageSequence<Rgba32>>(result.Value).Frames;
        Assert.Equal(3, frames.Count);
        Assert.Equal(new Rgba32(0, 0, 255, 255), frames[0].Image.Pixels[0]);
        Assert.Equal(new Rgba32(255, 0, 0, 255), frames[1].Image.Pixels[0]);
        Assert.Same(frames[0].Image, frames[2].Image);
        Assert.Equal(TimeSpan.FromMilliseconds(50), frames[0].Duration);
        Assert.Equal(TimeSpan.FromMilliseconds(200), frames[2].Duration);
        Assert.True(_codec.Decode(bytes, ImageFormat.Ani, new DecodeLimits(11, 3))
            is ImageReadError { Kind: ImageReadErrorKind.PixelLimitExceeded });
        Assert.True(_codec.Decode(bytes, ImageFormat.Ani, new DecodeLimits(12, 2))
            is ImageReadError { Kind: ImageReadErrorKind.FrameLimitExceeded });
    }

    [Fact]
    public void RejectsTruncatedOrOversizedChunksAndInvalidIndices()
    {
        var encoded = Reordered();
        Assert.True(_codec.Decode(encoded.AsSpan(0, encoded.Length - 1), ImageFormat.Ani) is ImageReadError);
        foreach (var offset in new[] { 4, 16, 20, 24, 28, 60, 70, 94, 122, 144 })
        {
            var damaged = (byte[])encoded.Clone();
            BinaryPrimitives.WriteUInt32LittleEndian(damaged.AsSpan(offset), uint.MaxValue);
            Assert.True(_codec.Decode(damaged, ImageFormat.Ani) is ImageReadError, $"Offset {offset}");
        }
    }

    private byte[] Reordered()
    {
        // Preserve the writer's CUR payloads, but supply independent step and timing tables.
        var encoded = _codec.Encode(Animation(), ImageFormat.Ani);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(encoded.AsSpan(0, 56));
        writer.Write("JUNK"u8);
        writer.Write(1);
        writer.Write((short)7); // one data byte, one pad byte
        writer.Write("rate"u8);
        writer.Write(12);
        foreach (int jiffies in new[] { 3, 6, 12 })
            writer.Write(jiffies);
        writer.Write("seq "u8);
        writer.Write(12);
        foreach (int index in new[] { 1, 0, 1 })
            writer.Write(index);
        writer.Write(encoded.AsSpan(72));
        var bytes = stream.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), bytes.Length - 8);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28), 3); // three steps
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(52), 3); // icon and sequence flags
        return bytes;
    }

    private static ImageSequence<Rgba32> Animation()
    {
        var red = Image<Rgba32>.Create(2, 2, pixels => pixels.Fill(new Rgba32(255, 0, 0, 255)));
        var blue = Image<Rgba32>.Create(2, 2, pixels => pixels.Fill(new Rgba32(0, 0, 255, 255)));
        return new ImageSequence<Rgba32>([new(red, TimeSpan.FromMilliseconds(100)), new(blue, TimeSpan.FromMilliseconds(150))]);
    }
}
