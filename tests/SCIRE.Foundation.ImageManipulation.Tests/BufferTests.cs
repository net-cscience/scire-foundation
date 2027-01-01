using SCIRE.Foundation.ImageManipulation.Magick;

namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class BufferTests
{
    [Fact]
    public void ViewAliasesPaddingAwareSliceWhileOwnedCopyRemainsStable()
    {
        byte[] storage = [1, 2, 3, 4, 5, 6, 99, 7, 8, 9, 10, 11, 12];
        var view = new ImageView<Rgb24>(2, 2, storage, stride: 7).Slice(new PixelRect(1, 0, 1, 2));
        var copy = view.ToImage();
        Assert.Equal(7, view.Stride);
        storage[10] = 20;
        Assert.Equal(new Rgb24(20, 11, 12), view.GetRow(1)[0]);
        Assert.Equal(new Rgb24(10, 11, 12), copy.Pixels[1]);
        byte[] target = [0, 0, 0, 88, 0, 0, 0, 77];
        copy.CopyBytesTo(target, stride: 4);
        Assert.Equal(new byte[] { 4, 5, 6, 88, 10, 11, 12, 77 }, target);
    }

    [Fact]
    public void RejectsTruncatedAndOverflowingBuffersBeforeWriting()
    {
        var image = Image<Gray16>.CopyFrom(1, 2, [new(3), new(4)]);
        byte[] target = [1, 2, 3, 4];
        Assert.Throws<ArgumentException>(() => image.CopyBytesTo(target, 3));
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, target);
        Assert.Throws<ArgumentException>(() => Image<Rgba32>.FromBytes(1, 2, target, int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => Image<Gray16>.FromBytes(int.MaxValue, int.MaxValue, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.AsView().Slice(new PixelRect(1, 0, int.MaxValue, 1)));
    }

    [Fact]
    public void GenericResizePreservesSubByteDifferencesAndHdr()
    {
        var image = Image<Gray16>.CopyFrom(2, 1, [new(1), new(3)]);
        Assert.Equal(new Gray16(2), image.Resize(new Stretch(1, 1)).Pixels[0]);
        var hdr = Image<RgbaVector>.CopyFrom(2, 1, [new(2, -1, 0, 1), new(4, 0, 1, 1)]);
        Assert.Equal(new RgbaVector(3, -0.5f, 0.5f, 1), hdr.Resize(new Stretch(1, 1)).Pixels[0]);
    }

    [Fact]
    public void ProcessorsReadOnlyTheSourceAndRowEditsAreIsolated()
    {
        var source = Image<Gray8>.FromBytes(2, 2, [1, 2, 3, 4]);
        var transformed = source.ProcessRows((y, row) => row[0] = new Gray8((byte)(y + 5))).Apply(new LastRow());
        Assert.Equal(new byte[] { 6, 4 }, transformed.PixelBytes.ToArray());
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, source.PixelBytes.ToArray());
    }

    [Fact]
    public void MagickOperationsUseAPrivateRasterAndAllowNewDimensions()
    {
        var source = Image<Rgba32>.CopyFrom(2, 1, [new(10, 20, 30, 255), new(20, 40, 60, 255)]);
        var result = source.ApplyMagick(frame => { frame.Negate(ImageMagick.Channels.RGB); frame.Rotate(90); });
        Assert.Equal((1, 2), (result.Width, result.Height));
        Assert.Equal(new Rgba32(245, 235, 225, 255), result.Pixels[0]);
        Assert.Equal(new Rgba32(10, 20, 30, 255), source.Pixels[0]);
    }

    private sealed class LastRow : IImageProcessor<Gray8>
    {
        public Image<Gray8> Process(IReadOnlyImage<Gray8> source) =>
            Image<Gray8>.CopyFrom(source.Width, 1, source.GetRow(source.Height - 1));
    }
}
