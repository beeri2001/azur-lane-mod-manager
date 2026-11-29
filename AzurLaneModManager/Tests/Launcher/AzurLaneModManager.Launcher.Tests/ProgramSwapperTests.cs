using AzurLaneModManager.Releases;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Launcher.Tests;

public sealed class ProgramSwapperTests : IDisposable
{
    private const string DesktopLauncherFileName = "AzurLaneModManager - Desktop.exe";
    private const string ApiLauncherFileName = "AzurLaneModManager - Api.exe";
    private const string DesktopAppFileName = "AzurLaneModManager.DesktopApp.exe";
    private const string TrayProgramFileName = "AzurLaneModManager.Api.Tray.exe";
    private const string SettingsFileName = "appsettings.json";
    private const string LocalSettingsFileName = "appsettings.Local.json";
    private const string LeftBehindFileName = "left-behind.dll";

    private const string OldProgram = "old program";
    private const string NewProgram = "new program";
    private const string OldLauncher = "old launcher";
    private const string NewLauncher = "new launcher";
    private const string UsersSettings = "the user's settings";
    private const string UsersLocalSettings = "the user's local settings";
    private const string DefaultSettings = "the new version's default settings";
    private const string ModServerData = "the mod server's data";

    // The steps of a desktop app swap that touch files: copying the new launcher and putting it in place (before the journal is written), then moving the old
    //  directory away, moving the new one in, and the two settings files.
    private const int SwapOperationCount = 6;
    private const int FirstJournaledOperation = 3;

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly SwapRetryPolicy _noRetries = new SwapRetryPolicy(attempts: 1, delay: TimeSpan.Zero);

    private string ReleaseDirectory => _directory.Path;
    private string DesktopUpdateDirectory => Path.Combine(ReleaseDirectory, "Update", "DesktopApp");

    [Fact]
    public void TheSwapPutsTheNewDesktopAppAndItsLauncherInPlace()
    {
        CreateDesktopRelease();

        ProgramSwapResult result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        AssertDesktopAppSwapped();
    }

    [Fact]
    public void TheSwapCarriesOverTheUsersSettingsFiles()
    {
        CreateDesktopRelease();

        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(UsersSettings, ReadReleaseFile("DesktopApp", SettingsFileName));
        Assert.Equal(UsersLocalSettings, ReadReleaseFile("DesktopApp", LocalSettingsFileName));
    }

    [Fact]
    public void TheSwapLeavesNoFileOfTheOldVersionBehind()
    {
        CreateDesktopRelease();

        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.False(File.Exists(Path.Combine(ReleaseDirectory, "DesktopApp", LeftBehindFileName)));
    }

    [Fact]
    public void TheModServersSwapChangesOnlyTheApiAndItsLauncher()
    {
        CreateDesktopRelease();
        WriteFile(Path.Combine(ReleaseDirectory, "Api", TrayProgramFileName), OldProgram);
        WriteFile(Path.Combine(ReleaseDirectory, ApiLauncherFileName), OldLauncher);
        string apiUpdateDirectory = Path.Combine(ReleaseDirectory, "Update", "Api");
        WriteFile(Path.Combine(apiUpdateDirectory, "Api", TrayProgramFileName), NewProgram);
        WriteFile(Path.Combine(apiUpdateDirectory, ApiLauncherFileName), NewLauncher);

        ProgramSwapResult result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        Assert.Equal(NewProgram, ReadReleaseFile("Api", TrayProgramFileName));
        Assert.Equal(NewLauncher, ReadReleaseFile(ApiLauncherFileName));
        Assert.Equal(OldProgram, ReadReleaseFile("DesktopApp", DesktopAppFileName));
        Assert.Equal(OldLauncher, ReadReleaseFile(DesktopLauncherFileName));
        Assert.Equal(ModServerData, ReadReleaseFile("ApiData", "catalog.db"));
    }

    [Fact]
    public void AnUpdateWithoutTheNewProgramChangesNothing()
    {
        CreateDesktopRelease();
        Directory.Delete(Path.Combine(DesktopUpdateDirectory, "DesktopApp"), recursive: true);

        ProgramSwapResult result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.NewVersionMissing, result);
        AssertOldDesktopApp(OldLauncher);
    }

    [Fact]
    public void AFileOfTheOldVersionHeldOpenLeavesTheOldVersionInPlace()
    {
        CreateDesktopRelease();
        ProgramSwapResult result;
        using (OpenFile(Path.Combine(ReleaseDirectory, "DesktopApp", DesktopAppFileName)))
            result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.RolledBack, result);
        AssertOldDesktopApp(NewLauncher);
    }

    [Fact]
    public void AFileOfTheNewVersionHeldOpenPutsTheOldVersionBack()
    {
        CreateDesktopRelease();
        ProgramSwapResult result;
        using (OpenFile(Path.Combine(DesktopUpdateDirectory, "DesktopApp", DesktopAppFileName)))
            result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.RolledBack, result);
        AssertOldDesktopApp(NewLauncher);
    }

    [Fact]
    public void AFileHeldOpenForAMomentIsTriedAgain()
    {
        CreateDesktopRelease();
        FileStream heldFile = OpenFile(Path.Combine(ReleaseDirectory, "DesktopApp", DesktopAppFileName));
        ObservedSwapFileOperations fileOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations())
        {
            OnFailure = heldFile.Dispose
        };
        ProgramSwapper swapper = new ProgramSwapper(fileOperations, new SwapRetryPolicy(attempts: 2, delay: TimeSpan.Zero));

        ProgramSwapResult result;
        using (heldFile)
            result = swapper.Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        Assert.Equal(1, fileOperations.FailureCount);
        AssertDesktopAppSwapped();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ASwapInterruptedBeforeTheJournalLeavesTheOldProgramInPlace(int interruptedOperation)
    {
        CreateDesktopRelease();
        ObservedSwapFileOperations interruptedOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations())
        {
            BeforeOperation = operationNumber => ThrowWhenReached(operationNumber, interruptedOperation)
        };
        Assert.Throws<PowerCutException>(() => new ProgramSwapper(interruptedOperations, _noRetries).Apply(ReleaseDirectory, LaunchedProgram.DesktopApp));

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.NothingToFinish, result);
        AssertOldDesktopApp(OldLauncher);
    }

    [Fact]
    public void AFreshSwapClearsWhatAnEarlierUpdateLeftInPrevious()
    {
        CreateDesktopRelease();
        string previousDirectory = Path.Combine(DesktopUpdateDirectory, "Previous");
        WriteFile(Path.Combine(previousDirectory, "DesktopApp", DesktopAppFileName), "a version from before");
        WriteFile(Path.Combine(previousDirectory, DesktopLauncherFileName), "a launcher from before");

        ProgramSwapResult result = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        AssertDesktopAppSwapped();
        Assert.Equal(OldProgram, File.ReadAllText(Path.Combine(previousDirectory, "DesktopApp", DesktopAppFileName)));
        Assert.False(File.Exists(Path.Combine(previousDirectory, DesktopLauncherFileName)));
    }

    [Fact]
    public void AnUpdateDirectoryThatCouldNotBeDeletedIsDeletedAtTheNextStart()
    {
        CreateDesktopRelease();
        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        ProgramSwapResult heldResult;
        using (OpenFile(Path.Combine(DesktopUpdateDirectory, "Previous", "DesktopApp", DesktopAppFileName)))
            heldResult = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);
        bool leftAfterHeldStart = Directory.Exists(DesktopUpdateDirectory);
        ProgramSwapResult nextResult = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, heldResult);
        Assert.True(leftAfterHeldStart);
        Assert.Equal(ProgramSwapResult.Swapped, nextResult);
        Assert.False(Directory.Exists(DesktopUpdateDirectory));
        AssertDesktopAppSwapped();
    }

    [Theory]
    [InlineData(FirstJournaledOperation)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ASwapInterruptedBeforeEachJournaledStepIsFinishedAtTheNextStart(int interruptedOperation)
    {
        CreateDesktopRelease();
        ObservedSwapFileOperations interruptedOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations())
        {
            BeforeOperation = operationNumber => ThrowWhenReached(operationNumber, interruptedOperation)
        };
        Assert.Throws<PowerCutException>(() => new ProgramSwapper(interruptedOperations, _noRetries).Apply(ReleaseDirectory, LaunchedProgram.DesktopApp));

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        AssertDesktopAppSwapped();
        Assert.False(Directory.Exists(DesktopUpdateDirectory));
    }

    [Fact]
    public void AFullSwapHasTheNumberOfStepsTheInterruptedSwapsCover()
    {
        CreateDesktopRelease();
        ObservedSwapFileOperations fileOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations());

        new ProgramSwapper(fileOperations, _noRetries).Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(SwapOperationCount, fileOperations.OperationCount);
    }

    [Fact]
    public void AnInterruptedRollBackIsFinishedAtTheNextStart()
    {
        CreateDesktopRelease();
        // Without retries, the fourth operation (moving the new version in) fails on the held file, and the fifth is the first of moving the old version back.
        ObservedSwapFileOperations interruptedOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations())
        {
            BeforeOperation = operationNumber => ThrowWhenReached(operationNumber, 5)
        };
        using (OpenFile(Path.Combine(DesktopUpdateDirectory, "DesktopApp", DesktopAppFileName)))
            Assert.Throws<PowerCutException>(() => new ProgramSwapper(interruptedOperations, _noRetries).Apply(ReleaseDirectory, LaunchedProgram.DesktopApp));

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.RolledBack, result);
        AssertOldDesktopApp(NewLauncher);
    }

    [Fact]
    public void TheStartAfterAFinishedSwapDeletesTheUpdateDirectory()
    {
        CreateDesktopRelease();
        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.Swapped, result);
        AssertDesktopAppSwapped();
        Assert.False(Directory.Exists(DesktopUpdateDirectory));
    }

    [Fact]
    public void TheStartAfterAFinishedSwapLeavesNoEmptyUpdateDirectory()
    {
        CreateDesktopRelease();
        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.False(Directory.Exists(Path.Combine(ReleaseDirectory, "Update")));
    }

    [Fact]
    public void TheStartAfterAFinishedSwapLeavesTheOtherProgramsUpdateAlone()
    {
        CreateDesktopRelease();
        string apiUpdateLauncherPath = Path.Combine(ReleaseDirectory, "Update", "Api", ApiLauncherFileName);
        WriteFile(apiUpdateLauncherPath, NewLauncher);
        CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(NewLauncher, File.ReadAllText(apiUpdateLauncherPath));
    }

    [Fact]
    public void AStartWithoutAnUpdateHasNothingToFinish()
    {
        CreateDesktopRelease();
        Directory.Delete(Path.Combine(ReleaseDirectory, "Update"), recursive: true);

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.NothingToFinish, result);
    }

    [Fact]
    public void AStartLeavesAnUpdateThatWasNotStartedAlone()
    {
        CreateDesktopRelease();

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.NothingToFinish, result);
        AssertOldDesktopApp(OldLauncher);
        Assert.Equal(NewProgram, File.ReadAllText(Path.Combine(DesktopUpdateDirectory, "DesktopApp", DesktopAppFileName)));
    }

    [Fact]
    public void AStartLeavesAnUpdateThatWasRolledBackAlone()
    {
        CreateDesktopRelease();
        using (OpenFile(Path.Combine(DesktopUpdateDirectory, "DesktopApp", DesktopAppFileName)))
            CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);

        ProgramSwapResult result = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ProgramSwapResult.NothingToFinish, result);
        AssertOldDesktopApp(NewLauncher);
    }

    [Fact]
    public async Task AStartDuringASwapLeavesItToTheLauncherDoingIt()
    {
        CreateDesktopRelease();
        using SemaphoreSlim swapPaused = new SemaphoreSlim(0);
        using SemaphoreSlim swapMayGoOn = new SemaphoreSlim(0);
        ObservedSwapFileOperations pausedOperations = new ObservedSwapFileOperations(new DiskSwapFileOperations())
        {
            BeforeOperation = operationNumber => PauseWhenReached(operationNumber, 3, swapPaused, swapMayGoOn)
        };
        Task<ProgramSwapResult> swap = Task.Run(() => new ProgramSwapper(pausedOperations, _noRetries).Apply(ReleaseDirectory, LaunchedProgram.DesktopApp));
        await swapPaused.WaitAsync(TestContext.Current.CancellationToken);

        ProgramSwapResult startResult = CreateSwapper().FinishInterrupted(ReleaseDirectory, LaunchedProgram.DesktopApp);
        ProgramSwapResult secondSwapResult = CreateSwapper().Apply(ReleaseDirectory, LaunchedProgram.DesktopApp);
        swapMayGoOn.Release();

        Assert.Equal(ProgramSwapResult.SwapInProgress, startResult);
        Assert.Equal(ProgramSwapResult.SwapInProgress, secondSwapResult);
        Assert.Equal(ProgramSwapResult.Swapped, await swap);
        AssertDesktopAppSwapped();
    }

    public void Dispose() =>
        _directory.Dispose();

    private ProgramSwapper CreateSwapper() =>
        new ProgramSwapper(new DiskSwapFileOperations(), _noRetries);

    // A release with the desktop app and its launcher, the user's settings and a file of the old version only, the mod server's data, and the new version
    //  unpacked into the desktop app's update directory.
    private void CreateDesktopRelease()
    {
        string oldDirectory = Path.Combine(ReleaseDirectory, "DesktopApp");
        WriteFile(Path.Combine(oldDirectory, DesktopAppFileName), OldProgram);
        WriteFile(Path.Combine(oldDirectory, SettingsFileName), UsersSettings);
        WriteFile(Path.Combine(oldDirectory, LocalSettingsFileName), UsersLocalSettings);
        WriteFile(Path.Combine(oldDirectory, LeftBehindFileName), OldProgram);
        WriteFile(Path.Combine(ReleaseDirectory, DesktopLauncherFileName), OldLauncher);
        WriteFile(Path.Combine(ReleaseDirectory, "ApiData", "catalog.db"), ModServerData);

        string newDirectory = Path.Combine(DesktopUpdateDirectory, "DesktopApp");
        WriteFile(Path.Combine(newDirectory, DesktopAppFileName), NewProgram);
        WriteFile(Path.Combine(newDirectory, SettingsFileName), DefaultSettings);
        WriteFile(Path.Combine(DesktopUpdateDirectory, DesktopLauncherFileName), NewLauncher);
    }

    private void AssertDesktopAppSwapped()
    {
        Assert.Equal(NewProgram, ReadReleaseFile("DesktopApp", DesktopAppFileName));
        Assert.Equal(NewLauncher, ReadReleaseFile(DesktopLauncherFileName));
        Assert.Equal(UsersSettings, ReadReleaseFile("DesktopApp", SettingsFileName));
        Assert.Equal(UsersLocalSettings, ReadReleaseFile("DesktopApp", LocalSettingsFileName));
        Assert.False(File.Exists(Path.Combine(ReleaseDirectory, "DesktopApp", LeftBehindFileName)));
        Assert.Equal(ModServerData, ReadReleaseFile("ApiData", "catalog.db"));
    }

    // The old program in place, with the launcher expected: a roll back keeps the new launcher, which starts the old program too.
    private void AssertOldDesktopApp(string expectedLauncher)
    {
        Assert.Equal(OldProgram, ReadReleaseFile("DesktopApp", DesktopAppFileName));
        Assert.Equal(expectedLauncher, ReadReleaseFile(DesktopLauncherFileName));
        Assert.Equal(UsersSettings, ReadReleaseFile("DesktopApp", SettingsFileName));
        Assert.Equal(UsersLocalSettings, ReadReleaseFile("DesktopApp", LocalSettingsFileName));
        Assert.Equal(OldProgram, ReadReleaseFile("DesktopApp", LeftBehindFileName));
        Assert.Equal(ModServerData, ReadReleaseFile("ApiData", "catalog.db"));
    }

    private string ReadReleaseFile(params string[] relativePath) =>
        File.ReadAllText(Path.Combine([ReleaseDirectory, .. relativePath]));

    private static void WriteFile(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }

    // Held open as a running program or a virus scanner holds it: readable, but not to be moved or deleted.
    private static FileStream OpenFile(string path) =>
        new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static void ThrowWhenReached(int operationNumber, int interruptedOperation)
    {
        if (operationNumber == interruptedOperation)
            throw new PowerCutException();
    }

    private static void PauseWhenReached(int operationNumber, int pausedOperation, SemaphoreSlim paused, SemaphoreSlim mayGoOn)
    {
        if (operationNumber != pausedOperation)
            return;

        paused.Release();
        mayGoOn.Wait(TestContext.Current.CancellationToken);
    }

    // Stands in for the power going off: the swap ends where it is, without undoing anything.
    private sealed class PowerCutException : Exception;
}
