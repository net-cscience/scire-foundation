# SCIRE.Foundation.ImageManipulation

The core package provides immutable RGB24 frames, spatial windows and thumbnail transforms on .NET 10. It has no external dependencies. Add `SCIRE.Foundation.ImageManipulation.Codecs` for JPEG and PNG I/O through SkiaSharp. The adapter includes Linux native assets.

## Prepare a frame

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

## Encoded images

`ImageCodec.Decode(bytes, maxPixels: 64_000_000)` accepts JPEG or PNG and reads the first frame in stored orientation. It composites transparency over black and discards metadata. Choose a smaller pixel limit for memory-constrained workers. `EncodePng()` preserves RGB samples. `EncodeJpeg()` defaults to quality 85. Callers own file I/O, cancellation and publication.
