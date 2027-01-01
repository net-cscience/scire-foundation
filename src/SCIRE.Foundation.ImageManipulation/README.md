# SCIRE.Foundation.ImageManipulation

SCIRE image processing targets .NET 11 and C# 15. All public pixel APIs work without unsafe code in the calling project.

| Package | Use |
| --- | --- |
| `SCIRE.Foundation.ImageManipulation` | Managed images, views, processing and spatial model inputs without external packages |
| `SCIRE.Foundation.ImageManipulation.Codecs` | Header inspection and first-frame JPEG or PNG via SkiaSharp |
| `SCIRE.Foundation.ImageManipulation.Magick` | Explicit-format raster and sequence I/O plus Magick.NET Q8 processing |

Choose the core alone or add the adapters you need. The adapters include native dependencies. See the [API specification](https://github.com/net-cscience/scire-foundation/blob/main/docs/image-manipulation-api.md) and [reference inventory](https://github.com/net-cscience/scire-foundation/blob/main/docs/image-manipulation-coverage.md) for the full target and remaining parity work.

## Typed image pipeline

```csharp
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Codecs;

static byte[] Preview(IImageDecoder reader, IImageEncoder writer, ReadOnlySpan<byte> bytes)
{
    return reader.Decode(bytes) switch
    {
        Image<Rgba32> image => writer.Encode(
            image.Resize(new Fit(512, 512)).GaussianSharpen(1f, 0.3f), new Jpeg(85)),
        ImageReadError error => throw new InvalidDataException(error.Message),
        null => throw new InvalidOperationException("Empty decoder result.")
    };
}
```

Use `new SkiaImageCodec()` for both interfaces. The adapter pins encoded input only during synchronous reads, decodes into the final RGBA buffer and borrows packed RGBA pixels for native encoding. The caller can reuse the input after the call.

`Image<TPixel>.FromBytes` copies the input. For synchronous processing of borrowed memory use `new ImageView<Rgb24>(width, height, bytes, stride)`. A slice retains the original stride. Call `.ToImage()` before the source is reused. All row strides are byte counts, including for 16-bit formats.

```csharp
static void ModelInput(Image<Rgb24> frame, PixelRect region, Span<float> output)
{
    var patch = frame.Crop(region).Resize(new Stretch(224, 224));
    patch.CopyToTensor(output, TensorLayout.Chw);
}
```

`CopyToTensor` supports CHW and HWC layouts with optional per-channel mean and standard deviation. The generic core supports RGB24, RGBA32, BGRA32, Gray8, Gray16, RGB48, RGBA64 and floating-point RGBA. Both native adapters exchange 8-bit channels. They discard embedded metadata and cannot preserve an HDR source's precision.

## Sequences and additional formats

```csharp
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Magick;

static byte[] ReencodeGif(ReadOnlySpan<byte> data)
{
    ISequenceCodec codec = new MagickImageCodec();
    var limits = new DecodeLimits(MaxPixels: 16_000_000, MaxFrames: 30);
    return codec.Decode(data, ImageFormat.Gif, limits) switch
    {
        ImageSequence<Rgba32> sequence => codec.Encode(sequence, ImageFormat.Gif),
        ImageReadError error => throw new InvalidDataException(error.Message),
        null => throw new InvalidOperationException("Empty sequence result.")
    };
}
```

The adapter accepts BMP, CUR, ICO, ANI, GIF, JPEG, JPEG XL, PNG, Netpbm (PBM, PGM, PPM), QOI, TGA, TIFF, WebP, HEIF/AVIF and OpenEXR. HEIF output uses AV1 in an AVIF container. Codec availability and supported subtypes vary by native build.

Use `GetCapabilities(format)` to check for a reader, writer or multiple-frame support on the current host. The sequence budget covers the sum of decoded frame sizes. Native codecs also allocate internal buffers. The limits do not cap process memory. The ANI writer uses top-left hotspots and infinite looping. GIF and ANI timing is quantized to the units of each format.

Use `image.ApplyMagick(frame => { frame.AutoLevel(); frame.MedianFilter(1); })` on an `Image<Rgba32>` for additional native tools. The operation receives a temporary private image. Do not retain or dispose that object. In the managed core, `ProcessRows` edits a copy and `Apply` accepts an `IImageProcessor<TPixel>`.

## Processing tools

The managed pipeline keeps the source pixel type. A typical chain is `image.Grayscale().GaussianBlur(1.2f).DetectEdges().BinaryThreshold(0.3f)`. For palette processing, use the optional RGBA8 adapter.

```csharp
using ImageMagick;
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Magick;

static Image<Rgba32> ReducePalette(Image<Rgba32> image) =>
    image.ApplyMagick(frame =>
    {
        frame.Equalize(Channels.RGB);
        frame.Quantize(new QuantizeSettings { Colors = 16, DitherMethod = DitherMethod.FloydSteinberg });
    });
```

## RGB convenience API

```csharp
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Codecs;

static byte[] Thumbnail(ReadOnlySpan<byte> rgb, int width, int height, int stride)
{
    var frame = RgbImage.FromRgb24(width, height, rgb, stride);
    return frame.ResizeToWidth(330).EncodeJpeg(quality: 85);
}
```

`FromRgb24` and `FromBgra32` copy the input. The decoder may reuse its buffer immediately. Strides are positive byte counts, with zero selecting packed rows. Rows run from top to bottom. BGRA import ignores alpha. `CopyBgra32To` writes opaque pixels and leaves any row padding untouched.

`Pixels` and `GetRow(y)` expose read-only, packed RGB bytes. Transforms preserve the input and may return it for a no-op. Frames use managed memory. Process one region at a time to limit peak memory.

## Prepare spatial inputs

```csharp
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Codecs;

static void ProcessRegions(byte[] encoded, Action<SpatialRegion, RgbImage> process)
{
    var frame = ImageCodec.Decode(encoded);
    foreach (var region in SpatialGrid.ClipSpatial.GetRegions(frame.Width, frame.Height))
        process(region, frame.Extract(region.Bounds));
}
```

`SpatialGrid.ClipSpatial` matches the default [CScience spatial CLIP grid](https://github.com/net-cscience/cscience-py-features-core/tree/1d95229d7e457af30ae807a6675cd6e8b9a96146/packages/cscience-feature-clip-spatial/src/cscience/features/clip_spatial). It places 3 rows × 4 columns of overlapping windows, each 30% of the image width and 40% of its height. Positions and sizes round to nearest with ties to even. At an edge the window shifts inward and retains its sampling center in the metadata. The row-major index remains stable even on tiny frames. For other layouts, use `new SpatialGrid(rows, columns, relativeWidth, relativeHeight)`.

A `PixelRect(x, y, width, height)` must be nonempty and fully inside the frame. Its right and bottom edges are exclusive.

| Operation | Result |
| --- | --- |
| `Crop(bounds)` | Exact pixels inside the rectangle |
| `Extract(bounds)` | Rectangle resized to the original frame size |
| `KeepOnly(bounds, fill)` | Original frame with the exterior filled |
| `MaskOut(bounds, fill)` | Original frame with the interior filled |
| `Resize(width, height)` | Exact dimensions, potentially changing aspect ratio |
| `ResizeToWidth(330)` | Proportional width-based thumbnail |
| `FitWithin(512, 512)` | Proportional downscale, no enlargement |
| `PadTo(390, 220)` | Proportional fit with centered padding, allowing enlargement |

Fill defaults to black. Resizing samples at pixel centers, clamps to the selected edges and rounds RGB channels to bytes. This differs from retaining floating-point tensors throughout model preprocessing. Embedding normalization and model execution belong to the caller.

## RGB convenience encoding

`ImageCodec.Decode(bytes, maxPixels: 64_000_000)` accepts JPEG or PNG and reads the first frame in stored orientation. It composites transparency over black and discards metadata. Choose a smaller pixel limit for memory-constrained workers. `EncodePng()` preserves RGB samples. `EncodeJpeg()` defaults to quality 85. Callers own file I/O, cancellation and publication.
