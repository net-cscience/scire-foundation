namespace SCIRE.Foundation.ImageManipulation;

/// <summary>
/// A zero-based grid position and its source pixels. The sampling center stays fixed
/// when the window shifts inwards to fit the image.
/// </summary>
public readonly record struct SpatialRegion(
    int Index, int Row, int Column, int CenterX, int CenterY, PixelRect Bounds);

/// <summary>Places rectangular windows at the centers of regularly spaced cells.</summary>
public sealed class SpatialGrid
{
    /// <summary>The overlapping 3 × 4 windows used by CScience spatial CLIP.</summary>
    public static SpatialGrid ClipSpatial { get; } = new(3, 4, 0.30, 0.40);

    /// <summary>Number of sampling positions along the vertical axis.</summary>
    public int Rows { get; }

    /// <summary>Number of sampling positions along the horizontal axis.</summary>
    public int Columns { get; }

    /// <summary>Window width as a fraction of the image width.</summary>
    public double RelativeWidth { get; }

    /// <summary>Window height as a fraction of the image height.</summary>
    public double RelativeHeight { get; }

    /// <summary>Creates a grid with positive cell counts and window fractions in (0, 1].</summary>
    public SpatialGrid(int rows, int columns, double relativeWidth, double relativeHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        if ((long)rows * columns > Array.MaxLength)
            throw new ArgumentOutOfRangeException(nameof(columns), "The grid has too many regions.");
        if (relativeWidth is not (> 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(relativeWidth));
        if (relativeHeight is not (> 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(relativeHeight));

        Rows = rows;
        Columns = columns;
        RelativeWidth = relativeWidth;
        RelativeHeight = relativeHeight;
    }

    /// <summary>
    /// Returns source regions in row-major order. Window sizes round to at least
    /// one pixel. Small images retain every index even if bounds coincide.
    /// </summary>
    public IReadOnlyList<SpatialRegion> GetRegions(int imageWidth, int imageHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(imageWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(imageHeight);

        int width = Math.Max(1, (int)Math.Round(RelativeWidth * imageWidth));
        int height = Math.Max(1, (int)Math.Round(RelativeHeight * imageHeight));
        var regions = new SpatialRegion[Rows * Columns];
        for (int row = 0; row < Rows; row++)
        {
            int centerY = Center(row, Rows, imageHeight);
            int y = Math.Clamp(centerY - height / 2, 0, imageHeight - height);
            for (int column = 0; column < Columns; column++)
            {
                int centerX = Center(column, Columns, imageWidth);
                int x = Math.Clamp(centerX - width / 2, 0, imageWidth - width);
                int index = row * Columns + column;
                regions[index] = new SpatialRegion(index, row, column, centerX, centerY,
                    new PixelRect(x, y, width, height));
            }
        }
        return regions;
    }

    private static int Center(int position, int count, int length)
    {
        // Match the Python spatial indexer's order of operations and round ties to even.
        double start = 0.5 / count;
        double step = count == 1 ? 0 : (1 - 2 * start) / (count - 1);
        return Math.Min(length - 1, (int)Math.Round((start + position * step) * length));
    }
}

/// <summary>Fractional image edges in [0, 1], with exclusive right and bottom edges.</summary>
public readonly record struct NormalizedRect(double Left, double Top, double Right, double Bottom);

/// <summary>Converts pixel coordinates to relative image coordinates.</summary>
public static class PixelRectExtensions
{
    /// <summary>Normalizes a nonempty rectangle against the dimensions of its source image.</summary>
    public static NormalizedRect Normalize(this PixelRect bounds, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        bounds.Validate(width, height);
        return new NormalizedRect(
            (double)bounds.X / width, (double)bounds.Y / height,
            (double)(bounds.X + bounds.Width) / width, (double)(bounds.Y + bounds.Height) / height);
    }
}
