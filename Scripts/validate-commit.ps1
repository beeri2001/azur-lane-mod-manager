<#
.SYNOPSIS
    Builds the whole solution from a commit in an isolated git worktree and runs all its tests, to validate it stands
    alone (independent of whatever is currently checked out or staged in the main working copy).

.DESCRIPTION
    Adds a detached worktree at the given commit, runs `dotnet build` against the full solution, checks the skipped
    tests, runs `dotnet test`, then removes the worktree again - success or failure. This is the same sequence used by
    hand after every commit in this repo (see the feedback-split-commits-must-build memory): `git worktree add
    --detach`, build, test, `git worktree remove --force`. Works equally well right after committing or long after the
    fact, against a branch tip, a tag, or any specific commit.

    Every commit must pass all tests. The only test that may be skipped with an attribute is one for a known bug that
    has a backlog item: `Skip = "Bug (Planning/Backlog/<item>.md): <what is wrong>"`, and that file must exist in the
    commit. Any other skip attribute fails the validation. (Tests that skip themselves at run time, such as the
    Windows-only ones with `Assert.SkipUnless`, are not attributes and are not affected.)

    The MobileApp/DesktopApp projects need Visual Studio's own JDK and Android SDK paths (a plain `dotnet build`
    only sees a Java 8 JRE on PATH here). Those paths are specific to this machine - pass them explicitly or set
    them once as environment variables (AZLM_JAVA_SDK_DIR / AZLM_ANDROID_SDK_DIR); the script does not guess or
    default them, since a wrong default would silently break on anyone else's machine.

.PARAMETER Commit
    The branch, tag, or commit to validate.

.PARAMETER JavaSdkDirectory
    Path to a JDK Android builds can use (falls back to $env:AZLM_JAVA_SDK_DIR).

.PARAMETER AndroidSdkDirectory
    Path to the Android SDK (falls back to $env:AZLM_ANDROID_SDK_DIR).

.PARAMETER KeepWorktree
    Do not remove the worktree afterwards (useful to inspect a failed build).

.EXAMPLE
    ./Scripts/validate-commit.ps1 -Commit feature/my-branch `
        -JavaSdkDirectory "D:\Programs (x86)\Microsoft Visual Studio\Shared\Android\openjdk\jdk-21.0.8" `
        -AndroidSdkDirectory "D:\Programs (x86)\Microsoft Visual Studio\Shared\Android\android-sdk"

.EXAMPLE
    $env:AZLM_JAVA_SDK_DIR = "D:\Programs (x86)\Microsoft Visual Studio\Shared\Android\openjdk\jdk-21.0.8"
    $env:AZLM_ANDROID_SDK_DIR = "D:\Programs (x86)\Microsoft Visual Studio\Shared\Android\android-sdk"
    ./Scripts/validate-commit.ps1 -Commit a1cde7d
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Commit,

    [string]$JavaSdkDirectory = $env:AZLM_JAVA_SDK_DIR,
    [string]$AndroidSdkDirectory = $env:AZLM_ANDROID_SDK_DIR,

    [switch]$KeepWorktree
)

$ErrorActionPreference = "Stop"

$repoRoot = (git rev-parse --show-toplevel)
if (-not $repoRoot) {
    throw "Not inside a git repository."
}

if (-not $JavaSdkDirectory -or -not $AndroidSdkDirectory) {
    throw "JavaSdkDirectory/AndroidSdkDirectory are required (pass them, or set AZLM_JAVA_SDK_DIR/AZLM_ANDROID_SDK_DIR). " +
          "These are specific to this machine - find them under Visual Studio's Tools > Options > Xamarin > Android Settings."
}

git -C $repoRoot rev-parse --verify "$Commit^{commit}" *> $null
if ($LASTEXITCODE -ne 0) {
    throw "'$Commit' does not resolve to a commit in this repository."
}

$sanitizedCommit = ($Commit -replace '[\\/:*?"<>| ]', '-')
# Kept short and close to the drive root: Android's build output nests deep enough (obj/bin under several
# platform/ABI directories) that a worktree under %TEMP% alone can exceed Windows' path-length limit on removal.
$worktreeRoot = (Get-Item $repoRoot).PSDrive.Root
$worktreePath = Join-Path $worktreeRoot "azlmv-$sanitizedCommit"

function Remove-WorktreeDirectory([string]$Path) {
    if (-not (Test-Path $Path)) {
        return
    }

    # Windows PowerShell turns a native command's redirected error output into an error record, which the script's
    # "Stop" preference makes terminating: git's "Filename too long" would end the script before the fallback below.
    # So errors only continue within this function. core.longpaths lets git remove the deeply nested build output itself.
    $ErrorActionPreference = "Continue"
    git -C $repoRoot -c core.longpaths=true worktree remove --force $Path 2>&1 | Out-Null
    if (-not (Test-Path $Path)) {
        return
    }

    # Long-path fallback: mirroring an empty directory over the target with robocopy, then removing the now-empty
    # directory, succeeds in cases where Remove-Item/rd fail with "Filename too long" on deeply nested paths.
    $empty = Join-Path $env:TEMP "azlmv-empty-$([guid]::NewGuid())"
    New-Item -ItemType Directory -Path $empty | Out-Null
    robocopy $empty $Path /MIR /NFL /NDL /NJH /NJS *> $null
    Remove-Item -Recurse -Force $empty -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $Path -ErrorAction SilentlyContinue
}

# The skip attributes in the test code that are not a known bug with a backlog item, one line per problem.
function Find-UnexplainedSkips([string]$Root) {
    $testsDirectory = Join-Path $Root "AzurLaneModManager\Tests"
    if (-not (Test-Path $testsDirectory)) {
        return @()
    }

    $problems = @()
    $testFiles = Get-ChildItem $testsDirectory -Recurse -Filter *.cs -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
    if (-not $testFiles) {
        return @()
    }

    foreach ($match in (Select-String -Path $testFiles.FullName -Pattern 'Skip\s*=\s*"([^"]*)' -AllMatches)) {
        $location = "$($match.Path.Substring($Root.Length + 1)):$($match.LineNumber)"

        foreach ($skip in $match.Matches) {
            $reason = $skip.Groups[1].Value
            $backlogMatch = [regex]::Match($reason, '^Bug \((Planning/Backlog/[^)]+\.md)\)')

            if (-not $backlogMatch.Success) {
                $problems += "${location}: a skipped test must be a known bug: Skip = `"Bug (Planning/Backlog/<item>.md): ...`""
            }
            elseif (-not (Test-Path (Join-Path $Root $backlogMatch.Groups[1].Value))) {
                $problems += "${location}: the backlog item $($backlogMatch.Groups[1].Value) does not exist"
            }
        }
    }

    return $problems
}

Remove-WorktreeDirectory $worktreePath
git -C $repoRoot worktree prune

Write-Host "Adding a detached worktree for '$Commit' at $worktreePath..."
git -C $repoRoot worktree add --detach $worktreePath $Commit
if ($LASTEXITCODE -ne 0) {
    throw "Could not create the worktree."
}

$buildSucceeded = $false
$skipProblems = @()
$testsSucceeded = $false

try {
    $solution = Join-Path $worktreePath "AzurLaneModManager\AzurLaneModManager.sln"

    Write-Host "Building $solution ..."
    dotnet build $solution -c Debug --nologo -v minimal `
        "-p:JavaSdkDirectory=$JavaSdkDirectory" `
        "-p:AndroidSdkDirectory=$AndroidSdkDirectory"
    $buildSucceeded = ($LASTEXITCODE -eq 0)

    if ($buildSucceeded) {
        Write-Host "Checking the skipped tests..."
        $skipProblems = @(Find-UnexplainedSkips $worktreePath)

        Write-Host "Running tests..."
        # global.json runs dotnet test on Microsoft.Testing.Platform. It runs the test assemblies the build above made,
        # not the solution (--solution): the .NET 11.0.100 SDK then asks the Android app for a device to run on, and
        # stops when it finds more than one emulator, although the app has no tests.
        $codeRoot = Join-Path $worktreePath "AzurLaneModManager"
        dotnet test --root-directory $codeRoot --test-modules "Tests/**/bin/Debug/*/AzurLaneModManager.*.Tests.dll"
        $testsSucceeded = ($LASTEXITCODE -eq 0)
    }
}
finally {
    if ($KeepWorktree) {
        Write-Host "Leaving the worktree at $worktreePath (-KeepWorktree)."
    }
    else {
        Write-Host "Removing the worktree..."
        Remove-WorktreeDirectory $worktreePath
        git -C $repoRoot worktree prune
    }
}

if (-not $buildSucceeded) {
    Write-Error "Build failed for '$Commit'."
    exit 1
}
if ($skipProblems.Count -gt 0) {
    $skipProblems | ForEach-Object { Write-Host $_ -ForegroundColor Red }
    Write-Error "'$Commit' skips tests that are not a known bug with a backlog item."
    exit 1
}
if (-not $testsSucceeded) {
    Write-Error "Tests failed for '$Commit'."
    exit 1
}

Write-Host "'$Commit' builds cleanly and its tests pass." -ForegroundColor Green
