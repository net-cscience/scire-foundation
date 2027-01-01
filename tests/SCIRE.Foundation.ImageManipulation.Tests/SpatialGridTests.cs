namespace SCIRE.Foundation.ImageManipulation.Tests;

public sealed class SpatialGridTests
{
    [Fact]
    public void ClipSpatialMatchesPythonRegionOrderAndEdgeShifts()
    {
        // SpatialIndexer and SquareProvider in cscience-py-features-core at 1d95229.
        var regions = SpatialGrid.ClipSpatial.GetRegions(100, 60);
        int[] centersX = [12, 38, 62, 88];
        int[] centersY = [10, 30, 50];
        int[] left = [0, 23, 47, 70];
        int[] top = [0, 18, 36];

        Assert.Equal(12, regions.Count);
        for (int i = 0; i < regions.Count; i++)
        {
            int row = i / 4, column = i % 4;
            var bounds = new PixelRect(left[column], top[row], 30, 24);
            Assert.Equal(new SpatialRegion(i, row, column, centersX[column], centersY[row], bounds), regions[i]);
        }
    }

    [Fact]
    public void ClipSpatialRoundsWindowSizesAndCentersToEven()
    {
        var regions = SpatialGrid.ClipSpatial.GetRegions(15, 9);
        Assert.Equal(new SpatialRegion(11, 2, 3, 13, 8, new PixelRect(11, 5, 4, 4)), regions[11]);
    }

    [Fact]
    public void SinglePixelRetainsAllRegionIndices()
    {
        var regions = SpatialGrid.ClipSpatial.GetRegions(1, 1);
        Assert.Equal(12, regions.Count);
        for (int i = 0; i < regions.Count; i++)
            Assert.Equal(new SpatialRegion(i, i / 4, i % 4, 0, 0, new PixelRect(0, 0, 1, 1)), regions[i]);
    }

    [Fact]
    public void SingleCellCanSelectTheWholeImage()
    {
        var grid = new SpatialGrid(1, 1, 1, 1);
        Assert.Equal(new SpatialRegion(0, 0, 0, 4, 2, new PixelRect(0, 0, 7, 5)),
            Assert.Single(grid.GetRegions(7, 5)));
    }

    [Fact]
    public void RejectsInvalidGridAndImageDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(0, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(1, -1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(65536, 65536, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(1, 1, double.NaN, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(1, 1, 1, 1.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialGrid(1, 1, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialGrid.ClipSpatial.GetRegions(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialGrid.ClipSpatial.GetRegions(1, -1));
    }
}
