// Builds a release of the whole suite, in the shape a user gets it once unpacked:
//
//   <output>/Build/win-x64/AzurLaneModManager - Desktop.exe   starts the desktop app
//   <output>/Build/win-x64/AzurLaneModManager - Api.exe       starts the mod server
//   <output>/Build/win-x64/DesktopApp/   the desktop app
//   <output>/Build/win-x64/Api/          the mod server (its Windows tray program and the Api), with its data set to ../ApiData
//   <output>/Build/win-x64/MobileApp/    the Android app's APK
//   <output>/Build/win-x64/ApiData/      the mod server's data, created by the mod server itself; a new build leaves it alone
//   <output>/Build/linux-arm64/          with --zip: the mod server for Linux on 64-bit ARM, such as a Raspberry Pi, and its start script
//   <output>/Build/linux-x64/            with --zip: the same for Linux on x64
//
// With --zip, it also creates the files to upload to the GitHub release from those builds, always without ApiData:
//
//   <output>/Release/AzurLaneModManager-desktop-and-api-win-x64.zip
//   <output>/Release/AzurLaneModManager.apk           the APK on its own (it installs straight onto a phone)
//   <output>/Release/AzurLaneModManager-api-linux-arm64.tar.gz
//   <output>/Release/AzurLaneModManager-api-linux-x64.tar.gz
//   <output>/Release/release-files.json               the list of the files above to download, which the mod server reads
//
// Every run replaces what an earlier one created: copying a publish over an older one leaves old files behind.
// Without --zip, the files in Release stay as they are.
//
// Run from the repository's root:
//   dotnet run Scripts/publish-release.cs -- --version <major.minor.patch> --keystore <path> [--key-alias <alias>] [--zip]
//       [--output <directory>] [--java-sdk <directory>] [--android-sdk <directory>] [--skip-mobile-app]
//
// --version is the release's version, as in its tag ("1.2.3" or "v1.2.3"), with minor and patch from 0 to 999; the file list records it.
// Android shows it as the app's version, and gets a version code from it that grows with every release (major × 1000000 + minor × 1000 + patch).
// --output defaults to AzurLaneModManager, where git ignores both directories.
// The Android app is signed with the release key in --keystore (or AZLM_KEYSTORE_PATH); its password is asked for, or read from AZLM_KEYSTORE_PASSWORD.
// Android only installs an update over an earlier install when both are signed with the same key, so the keystore is kept (and backed up) outside the repository.
// One is created once with the JDK's keytool:
//   keytool -genkeypair -keystore azurlanemodmanager.keystore -alias azurlanemodmanager -keyalg RSA -keysize 4096 -validity 36500
// The Android build needs a JDK and the Android SDK: --java-sdk and --android-sdk, or AZLM_JAVA_SDK_DIR and AZLM_ANDROID_SDK_DIR.
// The launchers are Native AOT, which needs Visual Studio's "Desktop development with C++" workload (its linker).

// The suite needs the .NET 11 SDK: a "dotnet" with an older one fails here already, before it asks for the keystore's password.
#:property TargetFramework=net11.0

using System.ComponentModel;
using System.Diagnostics;
using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

ReleaseOptions options;
try
{
    options = ReleaseOptions.Factory.FromArguments(args);
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);

    return 2;
}

try
{
    new ReleasePublisher(options).Publish();

    return 0;
}
catch (ReleaseFailedException exception)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine($"The release failed: {exception.Message}");

    return 1;
}

/// <summary>
/// What a run of the script publishes, and where.
/// </summary>
internal sealed class ReleaseOptions
{
    public string RepositoryDirectory { get; }

    public string OutputDirectory { get; }

    public bool CreatesZip { get; }

    public bool SkipsMobileApp { get; }

    public string? KeystorePath { get; }

    public string KeyAlias { get; }

    public string? JavaSdkDirectory { get; }

    public string? AndroidSdkDirectory { get; }

    public ReleaseVersion Version { get; }

    public ReleaseOptions(string repositoryDirectory, string outputDirectory, bool createsZip, bool skipsMobileApp, string? keystorePath, string keyAlias,
        string? javaSdkDirectory, string? androidSdkDirectory, ReleaseVersion version)
    {
        RepositoryDirectory = repositoryDirectory;
        OutputDirectory = outputDirectory;
        CreatesZip = createsZip;
        SkipsMobileApp = skipsMobileApp;
        KeystorePath = keystorePath;
        KeyAlias = keyAlias;
        JavaSdkDirectory = javaSdkDirectory;
        AndroidSdkDirectory = androidSdkDirectory;
        Version = version;
    }

    /// <summary>
    /// Reads the options from the command line.
    /// </summary>
    public static class Factory
    {
        private const string DefaultKeyAlias = "azurlanemodmanager";

        private static readonly HashSet<string> Switches = ["--zip", "--skip-mobile-app"];
        private static readonly HashSet<string> ValueOptions = ["--version", "--output", "--keystore", "--key-alias", "--java-sdk", "--android-sdk"];

        /// <summary>
        /// The options in <paramref name="arguments"/>, with the environment variables and defaults for the ones not given.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// An argument is not known, an option has no value, or the version is missing or is not a valid release version.
        /// </exception>
        public static ReleaseOptions FromArguments(string[] arguments)
        {
            HashSet<string> switches = [];
            Dictionary<string, string> values = [];
            for (int index = 0; index < arguments.Length; index++)
            {
                string argument = arguments[index];
                if (Switches.Contains(argument))
                {
                    switches.Add(argument);
                    continue;
                }

                if (!ValueOptions.Contains(argument))
                    throw new ArgumentException($"Unknown argument: {argument}");
                if (index + 1 >= arguments.Length)
                    throw new ArgumentException($"{argument} needs a value.");

                index++;
                values[argument] = arguments[index];
            }

            string repositoryDirectory = FindRepositoryDirectory();
            string outputDirectory = Path.GetFullPath(values.GetValueOrDefault("--output") ?? Path.Combine(repositoryDirectory, "AzurLaneModManager"));
            string versionText = values.GetValueOrDefault("--version")
                ?? throw new ArgumentException("--version is needed: the release's version, such as 1.2.3.");

            return new ReleaseOptions(
                repositoryDirectory,
                outputDirectory,
                switches.Contains("--zip"),
                switches.Contains("--skip-mobile-app"),
                FullPathOrNull(values.GetValueOrDefault("--keystore") ?? Environment.GetEnvironmentVariable("AZLM_KEYSTORE_PATH")),
                values.GetValueOrDefault("--key-alias") ?? DefaultKeyAlias,
                FullPathOrNull(values.GetValueOrDefault("--java-sdk") ?? Environment.GetEnvironmentVariable("AZLM_JAVA_SDK_DIR")),
                FullPathOrNull(values.GetValueOrDefault("--android-sdk") ?? Environment.GetEnvironmentVariable("AZLM_ANDROID_SDK_DIR")),
                ReleaseVersion.Factory.FromText(versionText));
        }

        // The script is in the repository's Scripts directory; a file-based app is told where its file is.
        private static string FindRepositoryDirectory()
        {
            string scriptDirectory = AppContext.GetData("EntryPointFileDirectoryPath") as string
                ?? throw new ArgumentException("Run the script with \"dotnet run Scripts/publish-release.cs\".");

            return Path.GetFullPath(Path.Combine(scriptDirectory, ".."));
        }

        private static string? FullPathOrNull(string? path) =>
            string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path.Trim());
    }
}

/// <summary>
/// A release's version (major.minor.patch), and the version code Android compares between installs, which grows with every release.
/// </summary>
internal sealed class ReleaseVersion
{
    private const int MaximumMinorOrPatch = 999;

    // Android's highest version code is 2100000000.
    private const int MaximumMajor = 2099;

    /// <summary>
    /// The version as Android shows it: "1.2.3".
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Major × 1000000 + minor × 1000 + patch, so a later release always has a higher code.
    /// </summary>
    public int AndroidVersionCode { get; }

    public ReleaseVersion(int major, int minor, int patch)
    {
        Name = $"{major}.{minor}.{patch}";
        AndroidVersionCode = major * 1000000 + minor * 1000 + patch;
    }

    /// <summary>
    /// Reads a version from the command line.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The version in <paramref name="text"/>: "1.2.3", or the tag's "v1.2.3".
        /// </summary>
        /// <exception cref="ArgumentException">
        /// <paramref name="text"/> is not three whole numbers, major is above 2099, minor or patch is above 999, or the version is 0.0.0 (Android needs a code above 0).
        /// </exception>
        public static ReleaseVersion FromText(string text)
        {
            string[] parts = text.Trim().TrimStart('v').Split('.');
            if (parts.Length != 3)
                throw new ArgumentException($"--version must be major.minor.patch, such as 1.2.3, not \"{text}\".");

            int major = ParsePart(parts[0], MaximumMajor);
            int minor = ParsePart(parts[1], MaximumMinorOrPatch);
            int patch = ParsePart(parts[2], MaximumMinorOrPatch);
            if (major == 0 && minor == 0 && patch == 0)
                throw new ArgumentException("--version cannot be 0.0.0.");

            return new ReleaseVersion(major, minor, patch);

            int ParsePart(string part, int maximum)
            {
                if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value > maximum)
                    throw new ArgumentException(
                        $"--version \"{text}\" needs whole numbers, with major from 0 to {MaximumMajor} and minor and patch from 0 to {MaximumMinorOrPatch}.");

                return value;
            }
        }
    }
}

/// <summary>
/// Publishes the desktop app, the mod server and the Android app, and puts them into the release's shape.
/// </summary>
internal sealed class ReleasePublisher
{
    private const string ReleaseName = "AzurLaneModManager";
    private const string BuildDirectoryName = "Build";
    private const string ReleaseDirectoryName = "Release";
    private const string DesktopAppDirectoryName = "DesktopApp";
    private const string ApiDirectoryName = "Api";
    private const string ApiDataDirectoryName = "ApiData";
    private const string MobileAppDirectoryName = "MobileApp";
    private const string ApkFileName = ReleaseName + ".apk";
    // The file list and its kinds stay the same in every version, so an older mod server still finds a newer release's files; see Planning/Backlog/self-update.md.
    private const string FileListName = "release-files.json";
    private const int FileListFormat = 1;
    private const string DesktopAndApiKind = "desktop-and-api-win-x64";
    private const string AndroidKind = "android-arm64-and-x64";
    private const string ZipFileName = ReleaseName + "-" + DesktopAndApiKind + ".zip";
    private const string KeystorePasswordVariable = "AZLM_KEYSTORE_PASSWORD";
    private const string DesktopAppProject = "AzurLaneModManager/DesktopApp/AzurLaneModManager.DesktopApp/AzurLaneModManager.DesktopApp.csproj";
    private const string DesktopAppTargetFramework = "net11.0-windows10.0.19041.0";
    private const string WindowsRuntimeIdentifier = "win-x64";
    private const string LauncherProject = "AzurLaneModManager/Launcher/AzurLaneModManager.Launcher/AzurLaneModManager.Launcher.csproj";
    private const string LauncherProgramFileName = "AzurLaneModManager.Launcher.exe";

    // The launcher's LaunchedProgram, and the file name each launcher gets at the top of the release.
    private static readonly IReadOnlyDictionary<string, string> LauncherFileNames = new Dictionary<string, string>
    {
        ["DesktopApp"] = "AzurLaneModManager - Desktop.exe",
        ["ModServer"] = "AzurLaneModManager - Api.exe"
    };
    private const string MobileAppProject = "AzurLaneModManager/MobileApp/AzurLaneModManager.MobileApp/AzurLaneModManager.MobileApp.csproj";
    private const string MobileAppTargetFramework = "net11.0-android";
    private const string ApiProject = "AzurLaneModManager/Api/AzurLaneModManager.Api/AzurLaneModManager.Api.csproj";
    private const string ApiProgramFileName = "AzurLaneModManager.Api";
    private const string ApiSettingsFileName = "appsettings.json";
    private const string ApiDevelopmentSettingsFileName = "appsettings.Development.json";
    private const string LinuxStartScriptFileName = "azurlanemodmanager-api.sh";
    private const string LinuxNewLine = "\n";

    // The kind of each Linux download, and the runtime its mod server is published for.
    private static readonly IReadOnlyDictionary<string, string> LinuxRuntimeIdentifiers = new Dictionary<string, string>
    {
        ["api-linux-arm64"] = "linux-arm64",
        ["api-linux-x64"] = "linux-x64"
    };

    private static readonly IReadOnlyList<string> ProgramBuildProperties =
    [
        // The debug symbols inside the assemblies, so an error log's stack traces keep their line numbers without a .pdb next to every one.
        "-p:DebugType=embedded",
        // The doc comments are for building against the code, not for running it.
        "-p:PublishDocumentationFile=false",
        "-p:PublishReferencesDocumentationFiles=false"
    ];

    private readonly ReleaseOptions _options;
    private readonly string _buildDirectory;
    private readonly string _windowsBuildDirectory;
    private readonly string _releaseDirectory;
    private readonly IReadOnlyList<string> _uploadPaths;

    public ReleasePublisher(ReleaseOptions options)
    {
        _options = options;

        _buildDirectory = Path.Combine(options.OutputDirectory, BuildDirectoryName);
        _windowsBuildDirectory = Path.Combine(_buildDirectory, WindowsRuntimeIdentifier);
        _releaseDirectory = Path.Combine(options.OutputDirectory, ReleaseDirectoryName);

        string[] uploadFileNames = [ZipFileName, ApkFileName, .. LinuxRuntimeIdentifiers.Keys.Select(LinuxFileName), FileListName];
        IEnumerable<string> uploadPaths =
            from uploadFileName in uploadFileNames
            select Path.Combine(_releaseDirectory, uploadFileName);
        _uploadPaths = uploadPaths.ToList();
    }

    /// <summary>
    /// Publishes the builds, and the files to upload when the options ask for them, replacing earlier ones but not a mod server's data.
    /// </summary>
    /// <exception cref="ReleaseFailedException">A publish failed, or something it needs is missing.</exception>
    public void Publish()
    {
        // Asked first, so the run does not stop for it halfway.
        string? keystorePassword = _options.SkipsMobileApp ? null : ReadKeystorePassword();
        if (keystorePassword is not null)
            CheckKeystore(keystorePassword);

        // Read before the builds, which take the same commit for the programs.
        string? commit = _options.CreatesZip ? ReadCommit() : null;

        Console.WriteLine($"Build directory: {_buildDirectory}");
        RemoveEarlierWindowsBuild();
        if (commit is not null)
            RemoveEarlierUploads();

        PublishDesktopAppAndApi();
        PointApiToItsDataDirectory(Path.Combine(_windowsBuildDirectory, ApiDirectoryName), Path.Combine("..", ApiDataDirectoryName), Environment.NewLine);
        PublishLaunchers();

        if (keystorePassword is not null)
            PublishMobileApp(keystorePassword);

        if (commit is not null)
        {
            CreateZip();
            CopyApk();
            CreateLinuxDownloads();
            WriteFileList(commit);
        }

        Console.WriteLine();
        Console.WriteLine(commit is null ? "The build is ready." : "The release is ready.");
        if (commit is not null)
        {
            Console.WriteLine($"Tag commit {commit} for it: the mod server only takes the file list of the commit the release's tag points at.");
            Console.WriteLine("Upload these files to its GitHub release:");
            foreach (string uploadPath in _uploadPaths.Where(File.Exists))
                Console.WriteLine($"  {uploadPath}");
        }
    }

    private string ReadKeystorePassword()
    {
        if (_options.KeystorePath is null)
            throw new ReleaseFailedException("the Android app needs a release keystore: pass --keystore <path> (or set AZLM_KEYSTORE_PATH), or leave the app out with --skip-mobile-app.");
        if (!File.Exists(_options.KeystorePath))
            throw new ReleaseFailedException($"the keystore {_options.KeystorePath} does not exist.");

        string? passwordFromEnvironment = Environment.GetEnvironmentVariable(KeystorePasswordVariable);
        if (!string.IsNullOrEmpty(passwordFromEnvironment))
            return passwordFromEnvironment;

        Console.Write($"Password of {_options.KeystorePath}: ");
        StringBuilder password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            // Ctrl+V in a console that does not paste with it arrives as a control character, which no password holds.
            if (char.IsControl(key.KeyChar))
                continue;

            // A star per character, so a paste shows it arrived (and how long it was).
            password.Append(key.KeyChar);
            Console.Write('*');
        }

        Console.WriteLine();

        return password.ToString();
    }

    // A wrong password or alias otherwise only shows when the Android app is signed, after every build.
    private void CheckKeystore(string keystorePassword)
    {
        string keytoolPath = _options.JavaSdkDirectory is null
            ? "keytool"
            : Path.Combine(_options.JavaSdkDirectory, "bin", OperatingSystem.IsWindows() ? "keytool.exe" : "keytool");
        ProcessStartInfo startInfo = new ProcessStartInfo(keytoolPath)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[] { "-list", "-keystore", _options.KeystorePath!, "-alias", _options.KeyAlias, "-storepass:env", KeystorePasswordVariable })
            startInfo.ArgumentList.Add(argument);
        startInfo.Environment[KeystorePasswordVariable] = keystorePassword;

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception)
        {
            process = null;
        }

        if (process is null)
            throw new ReleaseFailedException($"keytool, to check the keystore, could not be started from {keytoolPath}: pass the JDK with --java-sdk (or set AZLM_JAVA_SDK_DIR).");

        using (process)
        {
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd() + errorTask.Result;
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                string reason = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? $"keytool ended with exit code {process.ExitCode}";

                throw new ReleaseFailedException($"the keystore {_options.KeystorePath} could not be opened with that password and alias \"{_options.KeyAlias}\" ({reason}).");
            }
        }
    }

    // Everything but the data: a mod server that runs from this directory keeps its mods.
    private void RemoveEarlierWindowsBuild()
    {
        Directory.CreateDirectory(_windowsBuildDirectory);
        foreach (string directoryName in new[] { DesktopAppDirectoryName, ApiDirectoryName, MobileAppDirectoryName })
            RemoveDirectory(Path.Combine(_windowsBuildDirectory, directoryName));

        foreach (string launcherFileName in LauncherFileNames.Values)
            File.Delete(Path.Combine(_windowsBuildDirectory, launcherFileName));
    }

    // Before the builds, so a release that fails halfway leaves no files of an earlier one to upload.
    private void RemoveEarlierUploads()
    {
        Directory.CreateDirectory(_releaseDirectory);
        foreach (string uploadPath in _uploadPaths)
            File.Delete(uploadPath);
    }

    private static void RemoveDirectory(string directory)
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    // The desktop app's project publishes the tray program along with it, here into the Api directory next to the app's.
    // Both self-contained, so a user does not need .NET installed; the tray program as a single file (the desktop app's project does that).
    // The runtime as an override, which (unlike --runtime) is the app's only and not also its libraries' (a WinUI library built for one gives the app no resources).
    private void PublishDesktopAppAndApi()
    {
        Console.WriteLine();
        Console.WriteLine("Publishing the desktop app and the mod server...");
        RunDotnet(
            [
                "publish", Path.Combine(_options.RepositoryDirectory, DesktopAppProject),
                "--configuration", "Release",
                "--framework", DesktopAppTargetFramework,
                $"-p:RuntimeIdentifierOverride={WindowsRuntimeIdentifier}",
                "-p:SelfContained=true",
                .. ProgramBuildProperties,
                "--output", Path.Combine(_windowsBuildDirectory, DesktopAppDirectoryName),
                $"-p:ShippedApiPublishDir={Path.Combine(_windowsBuildDirectory, ApiDirectoryName)}{Path.DirectorySeparatorChar}"
            ],
            environment: []);
    }

    // A relative data directory is read from the program's directory, so "..\ApiData" is next to the Api directory.
    private void PointApiToItsDataDirectory(string apiDirectory, string dataDirectory, string newLine)
    {
        string settingsPath = Path.Combine(apiDirectory, ApiSettingsFileName);
        if (!File.Exists(settingsPath))
            throw new ReleaseFailedException($"the mod server's settings are not at {settingsPath}.");

        JsonNode settings = JsonNode.Parse(File.ReadAllText(settingsPath))
            ?? throw new ReleaseFailedException($"{settingsPath} is empty.");
        JsonNode storage = settings["Storage"] ?? throw new ReleaseFailedException($"{settingsPath} has no Storage section.");
        storage["DataDirectory"] = dataDirectory;

        File.WriteAllText(settingsPath, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true, NewLine = newLine }) + newLine);
    }

    // The same launcher once for each program, each into a directory of its own (the launcher's file name is the same for both), then renamed at the top of the release.
    private void PublishLaunchers()
    {
        Console.WriteLine();
        Console.WriteLine("Publishing the launchers...");
        foreach (KeyValuePair<string, string> launcher in LauncherFileNames)
        {
            string publishDirectory = Path.Combine(Path.GetTempPath(), $"{ReleaseName}-launcher-publish-{Guid.NewGuid():N}");
            try
            {
                RunDotnet(
                    [
                        "publish", Path.Combine(_options.RepositoryDirectory, LauncherProject),
                        "--configuration", "Release",
                        "--runtime", WindowsRuntimeIdentifier,
                        "--output", publishDirectory,
                        $"-p:LaunchedProgram={launcher.Key}"
                    ],
                    environment: []);

                File.Copy(Path.Combine(publishDirectory, LauncherProgramFileName), Path.Combine(_windowsBuildDirectory, launcher.Value));
            }
            finally
            {
                RemoveDirectory(publishDirectory);
            }
        }
    }

    // One APK for phones and emulators (a release build holds every Android architecture), signed with the release key.
    // The password reaches the build through the environment, not the command line.
    private void PublishMobileApp(string keystorePassword)
    {
        Console.WriteLine();
        Console.WriteLine("Publishing the Android app...");
        RemoveEarlierMobileAppReleaseBuild();
        string publishDirectory = Path.Combine(Path.GetTempPath(), $"{ReleaseName}-mobile-publish-{Guid.NewGuid():N}");
        try
        {
            List<string> arguments =
            [
                "publish", Path.Combine(_options.RepositoryDirectory, MobileAppProject),
                "--configuration", "Release",
                "--framework", MobileAppTargetFramework,
                "--output", publishDirectory,
                "-p:AndroidPackageFormat=apk",
                $"-p:ApplicationDisplayVersion={_options.Version.Name}",
                $"-p:ApplicationVersion={_options.Version.AndroidVersionCode}",
                "-p:AndroidKeyStore=true",
                $"-p:AndroidSigningKeyStore={_options.KeystorePath}",
                $"-p:AndroidSigningKeyAlias={_options.KeyAlias}",
                $"-p:AndroidSigningStorePass=env:{KeystorePasswordVariable}",
                $"-p:AndroidSigningKeyPass=env:{KeystorePasswordVariable}"
            ];
            if (_options.JavaSdkDirectory is not null)
                arguments.Add($"-p:JavaSdkDirectory={_options.JavaSdkDirectory}");
            if (_options.AndroidSdkDirectory is not null)
                arguments.Add($"-p:AndroidSdkDirectory={_options.AndroidSdkDirectory}");

            RunDotnet(arguments, new Dictionary<string, string> { [KeystorePasswordVariable] = keystorePassword });

            string signedApkPath = Directory.EnumerateFiles(publishDirectory, "*-Signed.apk").SingleOrDefault()
                ?? throw new ReleaseFailedException($"the Android publish made no signed APK in {publishDirectory}.");

            string mobileAppDirectory = Path.Combine(_windowsBuildDirectory, MobileAppDirectoryName);
            Directory.CreateDirectory(mobileAppDirectory);
            File.Copy(signedApkPath, Path.Combine(mobileAppDirectory, ApkFileName));
        }
        finally
        {
            RemoveDirectory(publishDirectory);
        }
    }

    // An earlier release build counts as up to date when only the keystore changed, and its APK, signed with the earlier key, would be published again.
    private void RemoveEarlierMobileAppReleaseBuild()
    {
        string projectDirectory = Path.GetDirectoryName(Path.Combine(_options.RepositoryDirectory, MobileAppProject))!;
        foreach (string outputDirectoryName in new[] { "bin", "obj" })
            RemoveDirectory(Path.Combine(projectDirectory, outputDirectoryName, "Release"));
    }

    // The Windows build under the release's name, so it unpacks into one directory; without the data, which is the user's own.
    private void CreateZip()
    {
        Console.WriteLine();
        Console.WriteLine("Creating the zip...");
        string zipPath = Path.Combine(_releaseDirectory, ZipFileName);
        using ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (string launcherFileName in LauncherFileNames.Values)
            AddToZip(zip, Path.Combine(_windowsBuildDirectory, launcherFileName));

        foreach (string directoryName in new[] { DesktopAppDirectoryName, ApiDirectoryName, MobileAppDirectoryName })
        {
            string directory = Path.Combine(_windowsBuildDirectory, directoryName);
            if (!Directory.Exists(directory))
                continue;

            foreach (string filePath in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
                AddToZip(zip, filePath);
        }
    }

    // A build without the Android app has no APK to offer.
    private void CopyApk()
    {
        string apkPath = Path.Combine(_windowsBuildDirectory, MobileAppDirectoryName, ApkFileName);
        if (File.Exists(apkPath))
            File.Copy(apkPath, Path.Combine(_releaseDirectory, ApkFileName));
    }

    // The mod server alone, once for each Linux it is offered for, self-contained like the Windows one.
    private void CreateLinuxDownloads()
    {
        foreach (KeyValuePair<string, string> linux in LinuxRuntimeIdentifiers)
        {
            Console.WriteLine();
            Console.WriteLine($"Publishing the mod server for {linux.Value}...");
            string buildDirectory = Path.Combine(_buildDirectory, linux.Value);
            string apiDirectory = Path.Combine(buildDirectory, ApiDirectoryName);
            RemoveDirectory(apiDirectory);
            RunDotnet(
                [
                    "publish", Path.Combine(_options.RepositoryDirectory, ApiProject),
                    "--configuration", "Release",
                    "--runtime", linux.Value,
                    "--self-contained", "true",
                    .. ProgramBuildProperties,
                    "--output", apiDirectory
                ],
                environment: []);

            File.Delete(Path.Combine(apiDirectory, ApiDevelopmentSettingsFileName));
            // Always a forward slash: Linux reads a backslash as part of a name.
            PointApiToItsDataDirectory(apiDirectory, $"../{ApiDataDirectoryName}", LinuxNewLine);
            // Linux does not start a script with Windows line endings, which a checkout on Windows can have.
            string startScript = File.ReadAllText(Path.Combine(_options.RepositoryDirectory, "Scripts", LinuxStartScriptFileName));
            File.WriteAllText(Path.Combine(buildDirectory, LinuxStartScriptFileName), startScript.ReplaceLineEndings(LinuxNewLine));

            CreateTar(buildDirectory, Path.Combine(_releaseDirectory, LinuxFileName(linux.Key)));
        }
    }

    // The start script and the mod server, as a tar.gz, because a zip created on Windows does not say which files are programs.
    private static void CreateTar(string buildDirectory, string tarPath)
    {
        using FileStream file = File.Create(tarPath);
        using GZipStream gzip = new GZipStream(file, CompressionLevel.Optimal);
        using TarWriter tar = new TarWriter(gzip);

        string startScriptPath = Path.Combine(buildDirectory, LinuxStartScriptFileName);
        string apiDirectory = Path.Combine(buildDirectory, ApiDirectoryName);
        string apiProgramPath = Path.Combine(apiDirectory, ApiProgramFileName);
        string[] filePaths = [startScriptPath, .. Directory.EnumerateFiles(apiDirectory, "*", SearchOption.AllDirectories)];
        foreach (string filePath in filePaths)
        {
            string relativePath = Path.GetRelativePath(buildDirectory, filePath).Replace(Path.DirectorySeparatorChar, '/');
            using FileStream content = File.OpenRead(filePath);
            AddToTar(tar, relativePath, content, isProgram: filePath == startScriptPath || filePath == apiProgramPath);
        }
    }

    // Everyone may read the files, and only the user who unpacked them may change them.
    private static void AddToTar(TarWriter tar, string relativePath, Stream content, bool isProgram)
    {
        const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        const UnixFileMode ProgramMode = FileMode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        tar.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, $"{ReleaseName}/{relativePath}")
        {
            Mode = isProgram ? ProgramMode : FileMode,
            DataStream = content
        });
    }

    private static string LinuxFileName(string kind) =>
        $"{ReleaseName}-{kind}.tar.gz";

    // The list the mod server reads to find the release's files, with the commit the release is built from so a list of another release is refused.
    // It also records the release's version, which the mod server does not read yet.
    private void WriteFileList(string commit)
    {
        Console.WriteLine();
        Console.WriteLine("Writing the file list...");
        JsonObject files = new JsonObject
        {
            [DesktopAndApiKind] = DescribeFile(ZipFileName)
        };
        if (File.Exists(Path.Combine(_releaseDirectory, ApkFileName)))
            files[AndroidKind] = DescribeFile(ApkFileName);
        foreach (string linuxKind in LinuxRuntimeIdentifiers.Keys)
            files[linuxKind] = DescribeFile(LinuxFileName(linuxKind));

        JsonObject fileList = new JsonObject
        {
            ["format"] = FileListFormat,
            ["version"] = _options.Version.Name,
            ["commit"] = commit,
            ["files"] = files
        };
        File.WriteAllText(Path.Combine(_releaseDirectory, FileListName), fileList.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
    }

    private JsonObject DescribeFile(string fileName)
    {
        string filePath = Path.Combine(_releaseDirectory, fileName);
        string sha256;
        using (FileStream file = File.OpenRead(filePath))
            sha256 = Convert.ToHexStringLower(SHA256.HashData(file));

        return new JsonObject
        {
            ["name"] = fileName,
            ["size"] = new FileInfo(filePath).Length,
            ["hashes"] = new JsonObject { ["sha256"] = sha256 }
        };
    }

    // Changes that are not committed are built into the programs, but the list names the commit, so they are warned about.
    private string ReadCommit()
    {
        string commit = RunGit("rev-parse", "HEAD");
        if (commit.Length != 40 || !commit.All(Uri.IsHexDigit))
            throw new ReleaseFailedException("git could not tell the commit the release is built from.");

        if (RunGit("status", "--porcelain").Length > 0)
        {
            Console.WriteLine($"Warning: the repository has changes that are not committed; the release is built with them, but its file list names commit {commit}.");
            Console.WriteLine();
        }

        return commit.ToLowerInvariant();
    }

    private string RunGit(params string[] arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            WorkingDirectory = _options.RepositoryDirectory
        };
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception)
        {
            process = null;
        }

        if (process is null)
            throw new ReleaseFailedException("git, to read the commit the release is built from, could not be started.");

        using (process)
        {
            string output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new ReleaseFailedException($"git {arguments[0]} ended with exit code {process.ExitCode}.");

            return output;
        }
    }

    private void AddToZip(ZipArchive zip, string filePath)
    {
        string entryName = Path.Combine(ReleaseName, Path.GetRelativePath(_windowsBuildDirectory, filePath)).Replace(Path.DirectorySeparatorChar, '/');
        zip.CreateEntryFromFile(filePath, entryName, CompressionLevel.Optimal);
    }

    private void RunDotnet(IReadOnlyList<string> arguments, Dictionary<string, string> environment)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            WorkingDirectory = _options.RepositoryDirectory
        };
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);
        foreach (KeyValuePair<string, string> variable in environment)
            startInfo.Environment[variable.Key] = variable.Value;

        using Process process = Process.Start(startInfo) ?? throw new ReleaseFailedException("dotnet could not be started.");
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new ReleaseFailedException($"dotnet {arguments[0]} {Path.GetFileName(arguments[1])} ended with exit code {process.ExitCode}.");
    }
}

/// <summary>
/// A step of the release failed; the message says which, for the console.
/// </summary>
internal sealed class ReleaseFailedException : Exception
{
    public ReleaseFailedException(string message)
        : base(message)
    {
    }
}
