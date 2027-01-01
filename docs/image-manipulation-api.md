# SCIRE image manipulation API

The long-term target is feature parity with the [pinned ImageSharp inventory](image-manipulation-coverage.md). It covers 15 format families, 59 processing method names and 44 pixel types. This specification defines the first implementation and the interfaces for extending it. A matching format name alone does not establish subtype, precision or behavioral parity.

This API handles stills, image sequences and individual video frames in SCIRE Foundation. A frame may come from a reused FFmpeg buffer, a rendered view, or an encoded image. Consumers own frame timing, file I/O, model execution and source identifiers.

The imaging packages target **.NET 11 and C# 15**. See [supported runtimes](https://dotnet.microsoft.com/en-us/download/dotnet) and [union types](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union). Existing .NET 10 applications must retarget before referencing them. Other Foundation packages keep their current targets.

## Start with the caller

```csharp
using SCIRE.Foundation.ImageManipulation;
using SCIRE.Foundation.ImageManipulation.Codecs;

static byte[] Thumbnail(IImageEncoder encoder, ReadOnlySpan<byte> rgb, int width, int height, int stride)
{
    var frame = Image<Rgb24>.FromBytes(width, height, rgb, stride);
    var preview = frame.Resize(new Pad(390, 220));
    return encoder.Encode(preview, new Jpeg(85));
}

static void WriteRegion(Image<Rgb24> frame, SpatialRegion region, Span<float> chw)
{
    var patch = frame.Crop(region.Bounds).Resize(new Stretch(224, 224));
    patch.CopyToTensor(chw, TensorLayout.Chw);
}
```

The core namespace is `SCIRE.Foundation.ImageManipulation`. It has no package dependencies. The optional `.Codecs` package provides `SkiaImageCodec` behind the first-frame codec interfaces. The optional `.Magick` package provides `MagickImageCodec` for explicit-format sequence operations. Signatures omit access modifiers and repeat generic constraints only where needed. All pixel type arguments must be unmanaged and implement `IPixel<TSelf>`.

## 1. Pixels, buffers and lifetime

```csharp
public interface IPixel<TSelf> where TSelf : unmanaged, IPixel<TSelf>
{
    Vector4 ToVector4();
    static abstract TSelf FromVector4(Vector4 rgba);
    Rgba32 ToRgba32();
    static abstract TSelf FromRgba32(Rgba32 color);
}

public interface IReadOnlyImage<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    int Width { get; }
    int Height { get; }
    ReadOnlySpan<TPixel> GetRow(int y);
}
```

| Type | Contract |
| --- | --- |
| `Rgb24`, `Rgba32`, `Bgra32`, `Gray8` | Packed bytes in the declared channel order. Straight alpha. Gray uses rounded BT.601 luma |
| `Gray16`, `Rgb48`, `Rgba64`, `RgbaVector` | Native-endian 16-bit channels or four floats. Normalized vector conversion preserves extended range until conversion to bounded channels |
| `Image<TPixel>` | Sealed, immutable owner implementing `IReadOnlyImage<TPixel>`. Top-down, contiguous rows. Read-only `Pixels` and `PixelBytes` spans |
| `ImageView<TPixel>` | Read-only ref struct borrowing bytes for synchronous use. A slice keeps its parent's stride. Copy before reuse of the source buffer or asynchronous work |
| `PixelRect(X, Y, Width, Height)` | Integer pixel coordinates from the top left. Positive extents. Right and bottom exclusive |

```csharp
// Image<TPixel>
static Image<TPixel> FromBytes(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
static Image<TPixel> CopyFrom(int width, int height, ReadOnlySpan<TPixel> pixels)
static Image<TPixel> Create(int width, int height, Action<Span<TPixel>> initialize)
ImageView<TPixel> AsView()
void CopyBytesTo(Span<byte> destination, int stride = 0)
Image<TTarget> ConvertTo<TTarget>() where TTarget : unmanaged, IPixel<TTarget>
Image<Rgb24> CompositeOver(Rgb24 background)

// ImageView<TPixel>
ImageView(int width, int height, ReadOnlySpan<byte> pixels, int stride = 0)
int Width, Height, Stride
ReadOnlySpan<TPixel> GetRow(int y)
ImageView<TPixel> Slice(PixelRect region)
Image<TPixel> ToImage()
```

Imports copy, except the explicit view constructor. `Create` gives the initializer a zeroed span for one synchronous call before publishing the image. All strides are **bytes**. Zero selects packed rows. Padding is ignored on read and untouched on write. Required capacity is `(height - 1) * stride + rowBytes`. No trailing padding is required. Validate dimensions, products, offsets and capacities before allocation or writes. Conversion to an opaque format drops alpha. Call `CompositeOver` to blend first. No color profile conversion is implicit.

## 2. Processing

```csharp
public sealed record Stretch(int Width, int Height);
public sealed record Fit(int MaxWidth, int MaxHeight);
public sealed record Pad(int Width, int Height);
public sealed record FixedWidth(int Width);
public union ResizeTarget(Stretch, Fit, Pad, FixedWidth);

// Image<TPixel>
Image<TPixel> Resize(ResizeTarget target, Resampler sampler = Resampler.Bilinear, TPixel fill = default)
Image<TPixel> Crop(PixelRect region)
Image<TPixel> Extract(PixelRect region, Resampler sampler = Resampler.Bilinear)
Image<TPixel> KeepOnly(PixelRect region, TPixel fill = default)
Image<TPixel> MaskOut(PixelRect region, TPixel fill = default)
Image<TPixel> Flip(FlipAxis axis)
Image<TPixel> Rotate(QuarterTurn turn)
```

All transforms preserve the input. No-ops may reuse the owner. Chaining passes the previous output to the next operation. New processors can be ordinary extension methods consuming the row interface and producing an owned image.

| Request | Output |
| --- | --- |
| `Stretch(w,h)` | Exact dimensions |
| `Fit(w,h)` | Proportional fit inside the box, downscale only |
| `Pad(w,h)` | Proportional fit in either direction, centered on the exact canvas. Extra pixel goes right or below |
| `FixedWidth(w)` | Preserve aspect ratio at the supplied width |
| `Crop` / `Extract` | Exact subimage / region resampled to the original dimensions |
| `KeepOnly` / `MaskOut` | Fill outside / inside the region, retaining frame coordinates |
| `FlipAxis.Horizontal` / `Vertical` | Reverse columns / rows |
| `QuarterTurn.Clockwise90`, `Half`, `CounterClockwise90` | Exact pixel permutations |

Resize dimensions round half up with a minimum of one. Nearest and bilinear sampling use pixel centers and clamp to the selected region. Bilinear interpolation uses premultiplied alpha in stored channel space, then returns straight alpha. Byte results round half up. Filling uses the pixel type's default value unless specified, including zero alpha for RGBA.

## 3. Retrieval

`SpatialGrid.ClipSpatial.GetRegions(width, height)` follows the [spatial CLIP reference](https://github.com/net-cscience/cscience-py-features-core/tree/1d95229d7e457af30ae807a6675cd6e8b9a96146/packages/cscience-feature-clip-spatial/src/cscience/features/clip_spatial). The 3 × 4 grid places 30% × 40% windows at half-cell centers. Sizes and centers round to nearest, ties to even. Shift edge windows inward and retain the original sampling centers. Preserve each row-major index on tiny images. Custom grids specify rows, columns and relative window width and height.

`SpatialRegion` carries `Index`, `Row`, `Column`, `CenterX`, `CenterY` and `Bounds`. `Bounds.Normalize(width, height)` returns fractional left, top, right and bottom edges. Use the dimensions of the image the grid was built on. After cropping or padding, the caller must identify the new coordinate space.

```csharp
void CopyToTensor(this Image<Rgb24> image, Span<float> destination, TensorLayout layout)
void CopyToTensor(this Image<Rgb24> image, Span<float> destination, TensorLayout layout,
                  Vector3 mean, Vector3 standardDeviation)
```

Write RGB in contiguous `Chw` or `Hwc` order. The default is `channel / 255f`. Explicit normalization applies `(channel / 255f - mean) / standardDeviation` per channel. Means must be finite and deviations finite and positive. Write exactly three floats per pixel and preserve a larger buffer's tail. Process regions one at a time. Resizing bytes before normalization can differ from resizing floating-point model inputs.

## 4. Codec boundaries

```csharp
public sealed record ImageInfo(int Width, int Height, ImageFormat Format, bool HasAlpha);
public sealed record ImageReadError(ImageReadErrorKind Kind, string Message);
public union IdentifyResult(ImageInfo, ImageReadError);
public union DecodeResult(Image<Rgba32>, ImageReadError);

public sealed record Png;
public sealed record Jpeg(int Quality = 85, Rgb24 Background = default);
public union ImageEncoding(Png, Jpeg);

public interface IImageDecoder
{
    IdentifyResult Identify(ReadOnlySpan<byte> encoded);
    DecodeResult Decode(ReadOnlySpan<byte> encoded, int maxPixels = 64_000_000);
}

public interface IImageEncoder
{
    byte[] Encode<TPixel>(Image<TPixel> image, ImageEncoding encoding)
        where TPixel : unmanaged, IPixel<TPixel>;
}
```

`Identify` inspects headers without allocating a decoded raster. `Decode` returns the first frame in stored orientation and checks pixel and byte limits before allocating output. The adapter preserves straight alpha for PNG. JPEG composites over the selected background and accepts quality 1–100. File metadata, multi-frame playback and additional formats are outside the still-frame contract.

```csharp
static Image<Rgb24> ReadFrame(IImageDecoder decoder, ReadOnlySpan<byte> data) =>
    decoder.Decode(data) switch
    {
        Image<Rgba32> frame => frame.CompositeOver(default),
        ImageReadError error => throw new InvalidDataException(error.Message),
        null => throw new InvalidOperationException("Decoder returned an empty result.")
    };
```

Malformed or unrecognized content returns `InvalidData`, a recognized unsupported codec returns `UnsupportedFormat`, and an oversized raster returns `PixelLimitExceeded`. Invalid arguments throw `ArgumentException` or a subtype. Empty default request unions are invalid. Implementations must always return a populated result. Case records keep union dispatch at request boundaries, outside pixel loops.

## 5. Sequences and codec selection

```csharp
public sealed record ImageFrame<TPixel>(Image<TPixel> Image, TimeSpan Duration);
public sealed record DecodeLimits(int MaxPixels = 64_000_000, int MaxFrames = 128);
public sealed record CodecCapabilities(bool CanRead, bool CanWrite, bool MultipleFrames);
public union SequenceResult(ImageSequence<Rgba32>, ImageReadError);

public interface ISequenceCodec
{
    CodecCapabilities GetCapabilities(ImageFormat format);
    SequenceResult Decode(ReadOnlySpan<byte> encoded, ImageFormat format, DecodeLimits? limits = null);
    byte[] Encode(ImageSequence<Rgba32> sequence, ImageFormat format);
}
```

`ImageSequence<TPixel>(IEnumerable<ImageFrame<TPixel>> frames, int repeatCount = 0)` snapshots a nonempty ordered list. Frames may have different sizes. Duration is nonnegative and zero denotes an untimed page. Zero repeats denotes infinite animation. Validate the combined pixel count and the frame count. Report `FrameLimitExceeded` for excessive sequences and reject unsupported multi-frame output.

The format keys are `Ani`, `Bmp`, `Cur`, `Exr`, `Gif`, `Heif`, `Avif`, `Ico`, `Jpeg`, `JpegXl`, `Pbm`, `Pgm`, `Ppm`, `Png`, `Qoi`, `Tga`, `Tiff` and `Webp`. Query the adapter at runtime. Some families have multiple keys. HEIF output follows the [reference AV1 writer](https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Heif/HeifEncoder.cs) and writes an AVIF file. ANI preserves step order and timing at 1/60 s resolution, uses the largest raster per resource when reading and writes one top-left-hotspot cursor per step. ANI output requires infinite looping and frames up to 256 × 256. The Q8 adapter is a raster interchange path. It quantizes HDR and high-depth files to RGBA8 and drops embedded metadata. A caller requiring exact HDR samples or metadata preservation must not use this path.

## 6. Processing extensions

```csharp
public interface IImageProcessor<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    Image<TPixel> Process(IReadOnlyImage<TPixel> source);
}

public delegate void PixelRowOperation<TPixel>(int y, Span<TPixel> row) where TPixel : unmanaged;

// Image<TPixel>
Image<TPixel> Apply(IImageProcessor<TPixel> processor)
Image<TPixel> ProcessRows(PixelRowOperation<TPixel> operation)
Image<TPixel> DrawImage(Image<TPixel> foreground, int x, int y, float opacity = 1)
Image<TPixel> Convolve(ReadOnlySpan<float> kernel, int width, int height)
```

A processor can change dimensions. Row callbacks see writable rows of a fresh copy, from top to bottom, for the duration of the call. Drawing clips at canvas edges and uses straight-alpha source-over. Standard operations are chainable and return the same pixel type.

| Family | First operations |
| --- | --- |
| Color | `Brightness(factor)`, `Contrast(factor)`, `Saturate(factor)`, `Opacity(factor)`, `Invert()`, `Grayscale()` |
| Binarization and effects | `BinaryThreshold(threshold)`, `Pixelate(blockSize)` |
| Neighborhood | `BoxBlur(radius)`, `GaussianBlur(sigma)`, `GaussianSharpen(sigma, amount)`, `DetectEdges()` |
| Optional native processing | `ApplyMagick(Action<IMagickImage<byte>> operation)` works on an isolated RGBA8 copy. Callbacks are synchronous, must leave the native object alive and cannot retain it |

## 7. Tested scope and remaining parity contracts

The [reference inventory](image-manipulation-coverage.md) defines the comparison set. The following tests exercise the implemented subset. All paths are relative to [the imaging test project](../tests/SCIRE.Foundation.ImageManipulation.Tests).

| Area | Evidence | Limit |
| --- | --- | --- |
| Raster families | `RasterFormatTests`, `MagickImageCodecTests`, `ImageCodecTests`, `CodecContractTests`, `AniTests` | Basic examples for all 15 families. Only selected channel depths, variants and encoder parameters |
| Sequences | Timed GIF and ANI, reordering, limits and malformed chunk checks | No APNG claim, full metadata round trip or custom cursor hotspots |
| Processing | `TransformTests`, `FilterTests`, `ConvolutionTests`, `NativeProcessingTests`, `BufferTests` | Managed filters, convolution, geometry, masks and compositing, plus selected native operations. Other processing algorithms require their own conformance fixtures |
| Precision | `PrecisionTests`, `BufferTests`, `RgbImageTests` | Eight managed pixel types, native I/O through RGBA8. All 65,536 grayscale levels tested through the managed conversion path |
| Retrieval | `SpatialGridTests`, `TensorTests` | Region order, coordinate normalization, mask boundaries and CHW/HWC packing. No model execution |

### Future interfaces

The following declarations are design targets, separate from the exported APIs. The document layer must preserve information that an RGBA8 raster cannot represent. The policy types are open for review.

```csharp
public interface IDocumentCodec<TPixel> where TPixel : unmanaged, IPixel<TPixel>
{
    CodecCapabilities GetCapabilities(ImageFormat format);
    ValueTask<IdentifyResult> IdentifyAsync(Stream input, CancellationToken cancellationToken);
    ValueTask<DocumentResult<TPixel>> ReadAsync(Stream input, DocumentReadOptions options,
        CancellationToken cancellationToken);
    ValueTask WriteAsync(Stream output, ImageDocument<TPixel> document,
        DocumentWriteOptions options, CancellationToken cancellationToken);
}

public union DocumentResult<TPixel>(ImageDocument<TPixel>, ImageReadError)
    where TPixel : unmanaged, IPixel<TPixel>;
```

Identify and read start at the current stream position. Identification should restore a seekable stream to that position. For non-seekable streams a bounded prefix reader must return the consumed bytes to the decoder. A cancelled write may have emitted a prefix. The caller controls atomic publication.

| Extension | Required semantics before shipping |
| --- | --- |
| `ImageDocument<TPixel>` | Pair a sequence with immutable document and frame metadata, stored orientation, resolution, profile payloads, frame offset, disposal and blend rules. Preserve unknown payloads when the target codec supports them |
| `IDocumentCodec<TPixel>` | Identify, read and write typed documents with explicit metadata and precision policies. Report unsupported precision before any narrowing. Provide cancellable stream operations, leave caller streams open, and bound non-seekable buffering |
| Encoder settings | Use records per format for compression, profiles, palettes, chroma, lossless modes, bit depth, interlacing and sequence options. Validate options against the selected writer ahead of encoding |
| Processor catalog | Add processors from the [inventory](image-manipulation-coverage.md#processing-extensions) with explicit algorithm variants, bounds and alpha rules. Compare against independent golden outputs and document deviations |
| Pixel and storage extensions | Add packed, premultiplied and high-depth formats with explicit conversion tests. Preserve exact unsigned 32-bit channel values outside normalized float conversion. Add segmented owners behind row access before supporting frames larger than one array |

A family counts as complete only after independent fixtures verify both directions, failure handling, and the relevant variants in the inventory. Native availability queries are useful for dispatch and insufficient for that claim.

## 8. Interop, compatibility and acceptance

Only the optional Skia adapter may use pointers. For synchronous decode, pin the input span, create a non-owning Skia data view, and dispose the codec and view before unpinning. This removes the extra copy of the entire encoded input. No pointer may escape the call or cross an await. Keep the managed core safe. Any future unsafe pixel loop must beat a checked reference on representative frames and pass byte comparisons for odd widths, padding, edges and tails.

The initial PR's `RgbImage` and static `ImageCodec` remain convenience APIs. Their existing source calls retain opaque RGB, ignored alpha on raw BGRA import, black compositing on decode, and exceptions for invalid encoded data. The new interfaces expose explicit failure results and alpha-preserving images.

Acceptance includes original tests, a consumer using only core interfaces, RGB/BGRA stride and buffer reuse, sliced views, transparent edges, every resize mode, grid coordinates, both tensor layouts, invalid and empty unions, codec pixel budgets, input lifetime and Release packaging.
