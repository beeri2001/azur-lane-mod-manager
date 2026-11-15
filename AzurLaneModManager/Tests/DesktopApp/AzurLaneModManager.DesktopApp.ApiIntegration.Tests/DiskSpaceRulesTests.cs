using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.DesktopApp.ApiIntegration.Storage;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class DiskSpaceRulesTests
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    private readonly DiskSpaceRules _rules = new DiskSpaceRules();

    [Theory]
    // Below 5 GB free, however small the disk.
    [InlineData(4, 500, true)]
    [InlineData(4, 20, true)]
    // At least 5 GB and at least a tenth free.
    [InlineData(6, 50, false)]
    // Below a tenth free, however much that is.
    [InlineData(40, 500, true)]
    [InlineData(60, 500, false)]
    public void SaysWhetherTheDiskIsAlmostFull(long freeGigabytes, long diskGigabytes, bool isAlmostFull)
    {
        DiskSpaceInfo diskSpace = new DiskSpaceInfo { FreeBytes = freeGigabytes * Gigabyte, TotalBytes = diskGigabytes * Gigabyte };

        Assert.Equal(isAlmostFull, _rules.IsAlmostFull(diskSpace));
    }

    [Fact]
    public void DoesNotCallADiskOfUnknownSpaceAlmostFull()
    {
        Assert.False(_rules.IsAlmostFull(new DiskSpaceInfo()));
    }

    [Theory]
    // Room for the upload with exactly what is kept free left over.
    [InlineData(0, true)]
    // One byte short of that.
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void SaysWhetherAnUploadFitsWithRoomKeptFree(long spareBytes, bool fits)
    {
        const long neededBytes = 3 * Gigabyte;
        DiskSpaceInfo diskSpace = new DiskSpaceInfo { FreeBytes = neededBytes + DiskSpaceRules.KeptFreeBytes + spareBytes, TotalBytes = 500 * Gigabyte };

        Assert.Equal(fits, _rules.HasRoomFor(neededBytes, diskSpace));
    }

    [Fact]
    public void KeepsFiveHundredMegabytesFree()
    {
        Assert.Equal(500L * 1024 * 1024, DiskSpaceRules.KeptFreeBytes);
    }

    [Fact]
    public void LetsAnUploadGoWhenTheSpaceIsUnknown()
    {
        Assert.True(_rules.HasRoomFor(500 * Gigabyte, new DiskSpaceInfo()));
    }
}
