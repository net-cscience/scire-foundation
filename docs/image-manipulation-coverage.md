# Image manipulation reference inventory

The baseline is [SixLabors/ImageSharp at `8263db6`][src], limited to `src/ImageSharp`. The tables identify observable behavior for independent conformance tests. Each method name counts once across overloads. Adjacent packages such as ImageSharp.Drawing have separate APIs.

## Format families

[Default configuration][Configuration] registers a detector, decoder and encoder for each of these 15 families. The columns distinguish important subtype and direction limits. A family can reject individual combinations of depth, compression, channel layout and frame count.

| Family | Read | Write |
| --- | --- | --- |
| [ANI][Formats-Ani] | Animated cursors and icons, repeated steps, timing and resolution variants | CUR or ICO frame resources with sequence and timing |
| [BMP][Formats-Bmp] | Windows and OS/2, palettes, bitfields, RLE4/8/24, Huffman 1D | 1/2/4/8/16/24/32-bit, RLE4/8 and 1-bit Huffman 1D where applicable |
| [CUR][Formats-Cur] | Multiple cursor sizes, BMP or PNG payloads and hotspots | BMP or PNG resources with per-frame hotspots |
| [OpenEXR][Formats-Exr] | Single-part scanlines with R/G/B/A/Y channels, uncompressed, ZIPS, ZIP, RLE, B44 or PXR24 | Single frame, UINT, HALF or FLOAT, uncompressed, ZIPS or ZIP |
| [GIF][Formats-Gif] | Still and animated indexed frames with local or global palettes, delay, disposal and repeat count | Still and animated GIF, palette selection, quantization and transparency |
| [HEIF / AVIF][Formats-Heif] | AV1 items, grids, auxiliary alpha and AVIF sequences | AV1 still images or sequences, lossy or lossless, with optional alpha. HEVC/HEIC is outside this codec |
| [ICO][Formats-Ico] | Multiple sizes and bit depths, BMP or PNG resources | BMP or PNG icon resources |
| [JPEG / JFIF][Formats-Jpeg] | 8- and 12-bit sequential and progressive DCT, including grayscale, RGB, YCbCr, CMYK and YCCK | 8-bit sequential or progressive, quality, chroma subsampling, interleaving and restart intervals |
| [JPEG XL][Formats-Jxl] | Modular and VarDCT, still and animated frames, extra channels | Lossless modular or lossy VarDCT, sequences, progressive output and extra channels |
| [Netpbm][Formats-Pbm] | PBM, PGM and PPM, plain P1–P3 and binary P4–P6. P7 PAM is unsupported | Plain and binary PBM, PGM and PPM, with 8/16-bit gray and color samples |
| [PNG / APNG][Formats-Png] | Grayscale, truecolor, indexed, alpha, Adam7 and animation. Also 8-bit CgBI RGB/RGBA | PNG and APNG, palette and alpha, bit depth, compression, filters and interlacing |
| [QOI][Formats-Qoi] | RGB/RGBA and color-space flags | Lossless image with selectable channel and color-space flags |
| [TGA][Formats-Tga] | Indexed, grayscale and truecolor images, raw or RLE, with image-origin handling | 8-bit grayscale or 15/16/24/32-bit truecolor, raw or RLE |
| [TIFF][Formats-Tiff] | Classic and BigTIFF, multiple pages, strips and tiles, with additional old-JPEG and WebP decoding | Classic multipage TIFF. Raw, PackBits, Deflate, LZW, JPEG or CCITT subject to sample layout |
| [WebP][Formats-Webp] | Lossy VP8 and lossless VP8L, alpha and animation | Lossy, lossless and near-lossless options, alpha and animation |

Verify the encoded subtype independently. A round trip alone can hide a fallback to a different compression mode. See the [EXR compression factories][Formats-Exr-Compression], [TIFF compression factories][Formats-Tiff-Compression] and [shared ICO/CUR resource handling][Formats-Icon].

## Processing extensions

The [extension groups][Processing-Extensions] and the separately declared [adaptive threshold operation][Processing-AdaptiveThresholdExtensions] expose 59 distinct method names. For each family, include applicable overload behaviors such as region bounds, alpha handling, processors in sequence, and same-size versus dimension-changing outputs.

| Group | Public operations |
| --- | --- |
| Pipeline and integral image | `CalculateIntegralImage`, `Mutate`, `Clone`, `CloneAs`, `ApplyProcessors` |
| [Transforms][Processing-Extensions-Transforms] | `AutoOrient`, `Crop`, `EntropyCrop`, `Flip`, `Pad`, `Resize`, `Rotate`, `RotateFlip`, `Skew`, `Swizzle`, `Transform` |
| [Binarization][Processing-Extensions-Binarization] | `AdaptiveThreshold`, `BinaryDither`, `BinaryThreshold` |
| [Convolution][Processing-Extensions-Convolution] | `BokehBlur`, `BoxBlur`, `Convolve`, `DetectEdges`, `GaussianBlur`, `GaussianSharpen`, `MedianBlur` |
| [Dithering][Processing-Extensions-Dithering] | `Dither` |
| [Drawing][Processing-Extensions-Drawing] | `DrawImage` |
| [Effects][Processing-Extensions-Effects] | `DisplacementMap`, `Light`, `Erode`, `Dilate`, `OilPaint`, `ProcessPixelRowsAsVector4`, `Pixelate`, `Turbulence` |
| [Filters][Processing-Extensions-Filters] | `BlackWhite`, `Brightness`, `ColorBlindness`, `ComponentTransfer`, `Contrast`, `Filter`, `Hue`, `Invert`, `Kodachrome`, `Lightness`, `Lomograph`, `LuminanceMask`, `Luminance`, `Opacity`, `Polaroid`, `Saturate`, `Sepia` |
| [Normalization][Processing-Extensions-Normalization] | `AutoLevel`, `HistogramEqualization` |
| [Overlays][Processing-Extensions-Overlays] | `BackgroundColor`, `Glow`, `Vignette` |
| [Quantization][Processing-Extensions-Quantization] | `Quantize` |

### Algorithm choices

| Family | Cases to distinguish |
| --- | --- |
| [Resize][Processing-ResizeMode] | Crop, Pad, BoxPad, Max, Min, Stretch, Manual. Include anchors, custom rectangles, companding and premultiplied alpha |
| [Resampling][Processing-KnownResamplers] | NearestNeighbor, Box, Triangle, Bicubic, CatmullRom, Hermite, Kaiser, Lanczos2/3/5/8, MitchellNetravali, Robidoux, RobidouxSharp, Spline, Welch |
| [Edge detection][Processing-KnownEdgeDetectorKernels] | Kayyali, Kirsch, Laplacian 3×3 and 5×5, Laplacian of Gaussian, Prewitt, Roberts Cross, Robinson, Scharr, Sobel |
| [Dithering][Processing-KnownDitherings] | Bayer 2×2, 4×4, 8×8 and 16×16, ordered 3×3, Atkinson, Burks, FloydSteinberg, JarvisJudiceNinke, Sierra2, Sierra3, SierraLite, StevensonArce, Stucki |
| [Quantization][Processing-KnownQuantizers] | Hexadecatree, Wu, WebSafe and Werner, with palette size and dithering choices |

## Pixel types

The [pixel implementations][PixelFormats-PixelImplementations] contain 44 public structs. Verify channel order, packed byte layout, ranges, alpha association and conversion precision independently. In particular, `Rgb96` and `Rgba128` store unsigned 32-bit channels. A float conversion can lose low bits.

| Representation | Reference types |
| --- | --- |
| Alpha and luminance | `A8`, `L8`, `L16`, `La16`, `La32` |
| Unsigned RGB, BGR and RG | `Rg32`, `Rgb24`, `Rgb48`, `Rgb96`, `Bgr24`, `Bgr48` |
| Straight alpha, integer channels | `Abgr32`, `Argb32`, `Bgra32`, `Bgra64`, `Rgba32`, `Rgba64`, `Rgba128` |
| Associated alpha, integer channels | `Abgr32P`, `Argb32P`, `Bgra32P`, `Bgra64P`, `Rgba32P`, `Rgba64P` |
| Packed bit fields | `Bgr565`, `Bgra4444`, `Bgra5551`, `Rgba1010102` |
| Vector and signed normalized storage | `Byte4`, `Short2`, `Short4`, `NormalizedByte2`, `NormalizedByte4`, `NormalizedByte4P`, `NormalizedShort2`, `NormalizedShort4` |
| Floating-point storage | `HalfSingle`, `HalfVector2`, `HalfVector4`, `HalfVector4P`, `RgbaHalf`, `RgbaHalfP`, `RgbaVector`, `RgbaVectorP` |

## Other conformance surfaces

| Area | Observable behavior |
| --- | --- |
| [Image and frame lifetime][src] | Typed and runtime-selected pixels, copied and borrowed buffers, explicit ownership transfer, row access, stride, conversion, cloning and disposal. Frame insertion, reordering, removal, export and cloning |
| [Encoded I/O][Formats] | Format detection, metadata-only identification, typed and untyped decoding, encoding, spans, files, streams, asynchronous I/O and cancellation. Check non-seekable input, stream position, integrity policy, partial reads, target-size decode and frame limits |
| [Metadata][Metadata] | Image and per-frame metadata, resolution and units, orientation, EXIF, ICC, IPTC, XMP, CICP, format-specific data, preserve/skip policies, frame timing, blending, disposal and repeat count |
| [Color][Color] and [profiles][ColorProfiles] | Named colors and palettes, hex parsing, working spaces, chromatic adaptation, ICC transforms and transfer functions including PQ and HLG. RGB, CMYK, CIE, HSL/HSV, Hunter Lab, LMS, XYB, YCbCr and YCCK conversions |
| [Composition][PixelFormats] and [processing][Processing] | Blend and alpha operators, matrix filters, component transfer, affine and projective transforms, reusable processors, region clipping and custom pixel operations |
| [Memory][Memory] and [advanced access][Advanced] | Contiguous and segmented allocations, allocation limits, wrapped memory, row iteration and configurable parallelism. Verify cleanup on failure and identical output across parallelism settings |

[src]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp
[Configuration]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Configuration.cs
[Formats-Ani]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Ani
[Formats-Bmp]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Bmp
[Formats-Cur]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Cur
[Formats-Exr]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Exr
[Formats-Gif]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Gif
[Formats-Heif]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Heif
[Formats-Ico]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Ico
[Formats-Jpeg]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Jpeg
[Formats-Jxl]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Jxl
[Formats-Pbm]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Pbm
[Formats-Png]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Png
[Formats-Qoi]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Qoi
[Formats-Tga]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Tga
[Formats-Tiff]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Tiff
[Formats-Webp]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Webp
[Formats-Exr-Compression]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Exr/Compression
[Formats-Tiff-Compression]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Tiff/Compression
[Formats-Icon]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats/Icon
[Processing-Extensions]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions
[Processing-AdaptiveThresholdExtensions]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/AdaptiveThresholdExtensions.cs
[Processing-Extensions-Transforms]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Transforms
[Processing-Extensions-Binarization]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Binarization
[Processing-Extensions-Convolution]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Convolution
[Processing-Extensions-Dithering]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Dithering
[Processing-Extensions-Drawing]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Drawing
[Processing-Extensions-Effects]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Effects
[Processing-Extensions-Filters]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Filters
[Processing-Extensions-Normalization]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Normalization
[Processing-Extensions-Overlays]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Overlays
[Processing-Extensions-Quantization]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/Extensions/Quantization
[Processing-ResizeMode]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/ResizeMode.cs
[Processing-KnownResamplers]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/KnownResamplers.cs
[Processing-KnownEdgeDetectorKernels]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/KnownEdgeDetectorKernels.cs
[Processing-KnownDitherings]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/KnownDitherings.cs
[Processing-KnownQuantizers]: https://github.com/SixLabors/ImageSharp/blob/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing/KnownQuantizers.cs
[PixelFormats-PixelImplementations]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/PixelFormats/PixelImplementations
[Formats]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Formats
[Metadata]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Metadata
[Color]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Color
[ColorProfiles]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/ColorProfiles
[PixelFormats]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/PixelFormats
[Processing]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Processing
[Memory]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Memory
[Advanced]: https://github.com/SixLabors/ImageSharp/tree/8263db6005fcba35f0576e4f57a4aacca09a724e/src/ImageSharp/Advanced
