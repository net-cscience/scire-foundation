namespace SCIRE.Foundation.ImageManipulation;

/// <summary>Raster formats recognized by the SCIRE codec interfaces. Check the selected codec's capabilities.</summary>
public enum ImageFormat
{
    /// <summary>Windows bitmap.</summary>
    Bmp,
    /// <summary>Graphics Interchange Format.</summary>
    Gif,
    /// <summary>Windows cursor.</summary>
    Cur,
    /// <summary>Windows icon.</summary>
    Ico,
    /// <summary>Tagged Image File Format.</summary>
    Tiff,
    /// <summary>Truevision TGA.</summary>
    Tga,
    /// <summary>Portable bitmap.</summary>
    Pbm,
    /// <summary>Portable graymap.</summary>
    Pgm,
    /// <summary>Portable pixmap.</summary>
    Ppm,
    /// <summary>Quite OK Image.</summary>
    Qoi,
    /// <summary>WebP.</summary>
    Webp,
    /// <summary>JPEG XL.</summary>
    JpegXl,
    /// <summary>AV1 Image File Format.</summary>
    Avif,
    /// <summary>OpenEXR.</summary>
    Exr,
    /// <summary>JPEG.</summary>
    Jpeg,
    /// <summary>Portable Network Graphics.</summary>
    Png,
    /// <summary>Animated cursor.</summary>
    Ani,
    /// <summary>High Efficiency Image File Format. Output uses the AV1 codec and AVIF brand.</summary>
    Heif
}

/// <summary>Stored dimensions, file format and alpha presence before decoding.</summary>
public sealed record ImageInfo(int Width, int Height, ImageFormat Format, bool HasAlpha);

/// <summary>Expected failures while reading encoded content.</summary>
public enum ImageReadErrorKind
{
    /// <summary>Invalid or unrecognized data.</summary>
    InvalidData,
    /// <summary>No decoder for the requested format.</summary>
    UnsupportedFormat,
    /// <summary>Raster exceeds the configured pixel budget.</summary>
    PixelLimitExceeded,
    /// <summary>Sequence exceeds the configured frame budget.</summary>
    FrameLimitExceeded
}

/// <summary>A content failure that a caller can handle without exceptions.</summary>
public sealed record ImageReadError(ImageReadErrorKind Kind, string Message);

/// <summary>Header data or a read failure.</summary>
public union IdentifyResult(ImageInfo, ImageReadError);

/// <summary>A decoded first frame in stored orientation or a read failure.</summary>
public union DecodeResult(Image<Rgba32>, ImageReadError);

/// <summary>Lossless PNG with alpha.</summary>
public sealed record Png;

/// <summary>JPEG quality in [1, 100] and background used for transparent pixels.</summary>
public sealed record Jpeg(int Quality = 85, Rgb24 Background = default);

/// <summary>An output encoding with the options specific to that encoding.</summary>
public union ImageEncoding(Png, Jpeg);

/// <summary>Synchronous reader for the first frame. The input can be reused after each call.</summary>
public interface IImageDecoder
{
    /// <summary>Inspects the header without constructing a decoded frame.</summary>
    IdentifyResult Identify(ReadOnlySpan<byte> encoded);

    /// <summary>Reads straight RGBA after checking the pixel budget.</summary>
    DecodeResult Decode(ReadOnlySpan<byte> encoded, int maxPixels = 64_000_000);
}

/// <summary>Converts typed frames to encoded bytes.</summary>
public interface IImageEncoder
{
    /// <summary>Returns owned bytes. Rejects an empty request or invalid encoding options.</summary>
    byte[] Encode<TPixel>(Image<TPixel> image, ImageEncoding encoding) where TPixel : unmanaged, IPixel<TPixel>;
}
