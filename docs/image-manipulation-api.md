# SCIRE image manipulation API

This specification covers still images and individual video frames in SCIRE Foundation. A frame may come from a reused FFmpeg buffer, a rendered view, or an encoded image. Consumers own frame timing, file I/O, model execution and source identifiers.

The two imaging packages target **.NET 11 and C# 15**. See [supported runtimes](https://dotnet.microsoft.com/en-us/download/dotnet) and [union types](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union). Existing .NET 10 applications must retarget before referencing them. Other Foundation packages keep their current targets.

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

The core namespace is `SCIRE.Foundation.ImageManipulation`. It has no package dependencies. The optional `.Codecs` package provides `SkiaImageCodec` behind the two core codec interfaces. The signatures below omit access modifiers and generic constraints where the enclosing type makes them clear.

## 1. Pixels, buffers and lifetime

```csharp
public interface IPixel<TSelf> where TSelf : unmanaged, IPixel<TSelf>
{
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

## 5. Interop, compatibility and acceptance

Only the optional native adapter may use pointers. For synchronous decode, pin the input span, create a non-owning Skia data view, and dispose the codec and view before unpinning. This removes the extra copy of the entire encoded input. No pointer may escape the call or cross an await. Keep the managed core safe. Any future unsafe pixel loop must beat a checked reference on representative frames and pass byte comparisons for odd widths, padding, edges and tails.

The initial PR's `RgbImage` and static `ImageCodec` remain convenience APIs. Their existing source calls retain opaque RGB, ignored alpha on raw BGRA import, black compositing on decode, and exceptions for invalid encoded data. The new interfaces expose explicit failure results and alpha-preserving images.

Acceptance includes original tests, a consumer using only core interfaces, RGB/BGRA stride and buffer reuse, sliced views, transparent edges, every resize mode, grid coordinates, both tensor layouts, invalid and empty unions, codec pixel budgets, input lifetime and Release packaging.
