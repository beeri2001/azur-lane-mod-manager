using AzurLaneModManager.AzurLaneFiles.Processes;

namespace AzurLaneModManager.AzurLaneFiles.Tests;

public sealed class AndroidProcessDumpReaderTests
{
    private readonly AndroidProcessDumpReader _dumpReader = new AndroidProcessDumpReader();

    [Theory]
    [InlineData("mumu-open", AppProcessActivities.HasActivities)]
    [InlineData("mumu-minimised", AppProcessActivities.HasActivities)]
    [InlineData("mumu-parked", AppProcessActivities.NoActivities)]
    [InlineData("mumu-not-running", AppProcessActivities.NotRecognised)]
    [InlineData("phone-open", AppProcessActivities.HasActivities)]
    [InlineData("phone-minimised", AppProcessActivities.HasActivities)]
    [InlineData("phone-parked", AppProcessActivities.NoActivities)]
    [InlineData("phone-not-running", AppProcessActivities.NotRecognised)]
    public void ReadsTheGamesStateFromARealDump(string dumpName, AppProcessActivities expected)
    {
        string dump = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ProcessDumps", $"{dumpName}.txt"));

        AppProcessActivities activities = _dumpReader.ReadActivities(dump, AzurLaneGame.PackageName);

        Assert.Equal(expected, activities);
    }

    [Fact]
    public void ActivitiesListedOutsideTheProcessEntryDoNotCount()
    {
        string dump = string.Join('\n',
            "ACTIVITY MANAGER RUNNING PROCESSES (dumpsys activity processes)",
            "  All known processes:",
            "  *APP* UID 10050 ProcessRecord{3152738 5338:com.YoStarEN.AzurLane/u0a50}",
            "    pid=5338",
            "    cached=true empty=true",
            "  Raw LRU list (dumpsys activity lru):",
            "    Activities:",
            "      - ActivityRecord{e589640 u0 com.YoStarEN.AzurLane/com.manjuu.azurlane.MainActivity t934}");

        AppProcessActivities activities = _dumpReader.ReadActivities(dump, AzurLaneGame.PackageName);

        Assert.Equal(AppProcessActivities.NoActivities, activities);
    }

    [Fact]
    public void AnotherAppsProcessAndActivitiesDoNotCount()
    {
        string dump = string.Join("\r\n",
            "  All known processes:",
            "  *APP* UID 10075 ProcessRecord{7b1c2d0 6001:com.YoStarEN.AzurLane.helper/u0a75}",
            "    Activities:",
            "      - ActivityRecord{1a2b3c4 u0 com.YoStarEN.AzurLane.helper/.MainActivity t935}",
            "  *APP* UID 10050 ProcessRecord{3152738 5338:com.YoStarEN.AzurLane/u0a50}",
            "    Activities:",
            "      - ActivityRecord{9f8e7d6 u0 com.example.other/.ShareActivity t936}",
            "  OOM levels:");

        AppProcessActivities activities = _dumpReader.ReadActivities(dump, AzurLaneGame.PackageName);

        Assert.Equal(AppProcessActivities.NoActivities, activities);
    }

    [Fact]
    public void ADumpWithoutAProcessEntryIsNotRecognised()
    {
        AppProcessActivities activities = _dumpReader.ReadActivities("Permission Denial: can't dump ActivityManager", AzurLaneGame.PackageName);

        Assert.Equal(AppProcessActivities.NotRecognised, activities);
    }
}
