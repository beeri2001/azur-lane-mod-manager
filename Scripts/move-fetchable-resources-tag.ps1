<#
.SYNOPSIS
    Moves the fetchable-resources tag to a commit, locally and on origin, so every Api fetches that commit's files.

.DESCRIPTION
    The Api reads the files in FetchableResources/ at this tag (see FetchableResources/README.md). The script changes
    nothing when the commit:

    - is not on a branch of origin: it does not push branches, so push first;
    - does not come after the commit the tag is on now: every installed Api would go back to older files;
    - changes nothing in FetchableResources/ since then: there is nothing for an Api to fetch.

    It says so and succeeds when the tag is on the commit already. Run it with -WhatIf to see what it would do.

.PARAMETER Commit
    The branch, tag, or commit to move the tag to.

.EXAMPLE
    ./Scripts/move-fetchable-resources-tag.ps1 -Commit 5bdd6ba

.EXAMPLE
    ./Scripts/move-fetchable-resources-tag.ps1 -Commit develop-desktop-app -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)]
    [string]$Commit
)

$ErrorActionPreference = 'Stop'

$tagName = 'fetchable-resources'
$resourcesDirectory = 'FetchableResources'
$remoteName = 'origin'

function Stop-WithMessage([string]$message) {
    Write-Host "Tag not moved: $message" -ForegroundColor Red
    exit 1
}

function Invoke-GitOrStop {
    & git @args
    if ($LASTEXITCODE -ne 0) {
        Stop-WithMessage "'git $args' failed."
    }
}

Set-Location (Split-Path -Parent $PSScriptRoot)

Invoke-GitOrStop fetch --quiet $remoteName

$newCommit = git rev-parse --verify --quiet "$Commit^{commit}"
if ($LASTEXITCODE -ne 0) {
    Stop-WithMessage "there is no commit '$Commit'."
}

$remoteTagLine = git ls-remote $remoteName "refs/tags/$tagName"
if ($LASTEXITCODE -ne 0) {
    Stop-WithMessage "could not read the tag on $remoteName."
}
if (-not $remoteTagLine) {
    Stop-WithMessage "$remoteName has no tag $tagName."
}
$currentCommit = ($remoteTagLine -split '\s+')[0]

if ($newCommit -eq $currentCommit) {
    Write-Host "The tag is on $newCommit already."
    exit 0
}

$remoteBranches = git branch --remotes --contains $newCommit
if (-not $remoteBranches) {
    Stop-WithMessage "$newCommit is not on a branch of $remoteName; push it first."
}

git cat-file -e "$currentCommit^{commit}"
if ($LASTEXITCODE -ne 0) {
    Stop-WithMessage "the tag's commit $currentCommit is not here."
}

git merge-base --is-ancestor $currentCommit $newCommit
if ($LASTEXITCODE -ne 0) {
    Stop-WithMessage "$newCommit does not come after the tag's commit $currentCommit."
}

$changedFiles = git diff --name-only $currentCommit $newCommit -- $resourcesDirectory
if (-not $changedFiles) {
    Stop-WithMessage "nothing in $resourcesDirectory changed since the tag's commit $currentCommit."
}

Write-Host "Moving $tagName from $currentCommit to $newCommit. Changed since then:"
$changedFiles | ForEach-Object { Write-Host "  $_" }

if (-not $PSCmdlet.ShouldProcess("$tagName on $remoteName", "Move to $newCommit")) {
    exit 0
}

Invoke-GitOrStop tag --force $tagName $newCommit
Invoke-GitOrStop push --force --quiet $remoteName "refs/tags/$($tagName):refs/tags/$tagName"

$movedTagLine = git ls-remote $remoteName "refs/tags/$tagName"
if (($movedTagLine -split '\s+')[0] -ne $newCommit) {
    Write-Host "The tag was pushed, but $remoteName does not show it on $newCommit." -ForegroundColor Red
    exit 1
}

Write-Host "Done: $tagName is on $newCommit on $remoteName."
