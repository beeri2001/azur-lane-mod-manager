using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.DesktopApp.ApiIntegration.Storage;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class DiskSpaceRulesTests
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly DiskSpaceRules _rules;

    public DiskSpaceRulesTests()
    {
        _rules = new DiskSpaceRules(_settingsStore, new UploadSpaceRule());
    }

    [Theory]
    // Below 5 GB free, however small or large the disk.
    [InlineData(4, 20, true)]
    [InlineData(4, 1000, true)]
    // 5 GB free or more, however small a share of the disk that is.
    [InlineData(5, 500, false)]
    [InlineData(40, 1000, false)]
    public void CallsTheDiskAlmostFullBelowFiveGigabytesFreeByDefault(long freeGigabytes, long diskGigabytes, bool isAlmostFull)
    {
        DiskSpaceInfo diskSpace = new DiskSpaceInfo { FreeBytes = freeGigabytes * Gigabyte, TotalBytes = diskGigabytes * Gigabyte };

        Assert.Equal(isAlmostFull, _rules.IsAlmostFull(diskSpace));
    }

    [Fact]
    public void HasFiveGigabytesAsTheDefaultThreshold()
    {
        Assert.Equal(5, DiskSpaceRules.DefaultAlmostFullGigabytes);
        Assert.Equal(5, _rules.AlmostFullGigabytes);
    }

    [Theory]
    [InlineData(49, true)]
    [InlineData(50, false)]
    public void CallsTheDiskAlmostFullBelowTheThresholdTheUserSet(long freeGigabytes, bool isAlmostFull)
    {
        _rules.SetAlmostFullGigabytes(50);
        DiskSpaceInfo diskSpace = new DiskSpaceInfo { FreeBytes = freeGigabytes * Gigabyte, TotalBytes = 1000 * Gigabyte };

        Assert.Equal(isAlmostFull, _rules.IsAlmostFull(diskSpace));
    }

    [Fact]
    public void KeepsTheThresholdInTheSettings()
    {
        _rules.SetAlmostFullGigabytes(20);

        Assert.Equal("20", _settingsStore.Read(Setting.DiskAlmostFullGigabytes));
        Assert.Equal(20, new DiskSpaceRules(_settingsStore, new UploadSpaceRule()).AlmostFullGigabytes);
    }

    [Fact]
    public void NeverCallsTheDiskAlmostFullWithAThresholdOfZero()
    {
        _rules.SetAlmostFullGigabytes(0);

        Assert.False(_rules.IsAlmostFull(new DiskSpaceInfo { FreeBytes = 0, TotalBytes = 500 * Gigabyte }));
    }

    [Theory]
    [InlineData("not a number")]
    [InlineData("-1")]
    [InlineData("2.5")]
    public void UsesTheDefaultThresholdWhenTheSavedOneIsNotValid(string saved)
    {
        _settingsStore.Write(Setting.DiskAlmostFullGigabytes, saved);

        Assert.Equal(DiskSpaceRules.DefaultAlmostFullGigabytes, _rules.AlmostFullGigabytes);
    }

    [Fact]
    public void RefusesANegativeThreshold()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _rules.SetAlmostFullGigabytes(-1));
        Assert.Null(_settingsStore.Read(Setting.DiskAlmostFullGigabytes));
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
