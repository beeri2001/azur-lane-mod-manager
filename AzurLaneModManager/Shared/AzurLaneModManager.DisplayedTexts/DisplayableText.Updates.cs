namespace AzurLaneModManager.DisplayedTexts;

public static partial class DisplayableText
{
    /// <summary>
    /// The update check, in both apps: the desktop app's home card and settings row, and the phone's settings row and mod server card.
    /// A state and one line each.
    /// </summary>
    public static class Updates
    {
        public const string Title = "Updates";
        public const string NotChecked = "Not checked yet";
        public const string NotCheckedHint = "Waiting for mod server";
        public const string Checking = "Checking…";
        public const string CheckingHint = "Asking mod server";
        public const string UpToDate = "Up to date";
        public const string NoRelease = "No release yet";
        public const string NoReleaseHint = "Nothing to update to";
        public const string CouldNotCheck = "Check failed";
        public const string CouldNotCheckHint = "Mod server or GitHub not reachable";
        public const string NotComparable = "Not a release build";
        public const string NotComparableHint = "Cannot compare this build";
        public const string ModServerOutdated = "Mod server outdated";
        public const string DetailSeparator = " · ";
        public const string OpenRelease = "Click to view release";
        public const string TapToOpenRelease = "Tap to view release";
        public const string OpenSettings = "Click to open settings";
        public const string ApiCardUpdateRecommended = "Update recommended";

        // The mod server could not read the ship list it fetched last, as a hint on the update and mod server cards, and on its own row in the settings.
        public const string ShipOrCharacterListTooNew = "Cannot update ship, character and skin lists";
        public const string ShipOrCharacterListTitle = "Ship, character and skin lists";
        public const string ShipOrCharacterListTooNewWithUpdate = "They can no longer be updated, so importing and editing may not recognize newer skins. Update the apps.";
        public const string ShipOrCharacterListTooNewWithoutUpdate = "This version can no longer update them. Importing and editing may not recognize newer skins.";

        // The apps' update: their buttons, what they ask before going on, and why they stopped.
        public const string Update = "Update";
        public const string UpdateModServer = "Update mod server";
        public const string RestartToUpdate = "Restart and update";
        public const string ConfirmUpdateMessage = "App and mod server restart to finish update.";
        public const string ModServerNotUpdatedMessage = "Updated app may no longer match mod server until mod server is updated too.";
        public const string UpdateAnyway = "Update app";
        public const string UpdateWorkRunning = "Mods are still being imported, edited or exported. Try again when that is done.";
        public const string UpdateFailedTitle = "Update failed";
        public const string UpdateNoModServer = "Mod server not found. Start it and try again.";
        public const string UpdateNotInRelease = "Only a release can update itself.";
        public const string UpdateNoNewerRelease = "No newer version found.";
        public const string UpdateZipNotOffered = "Mod server does not offer this update.";
        public const string UpdateZipNotReady = "Mod server is still downloading update. Try again later.";
        public const string UpdateAlreadyPreparing = "Update is already being prepared.";
        public const string UpdateNoRoom = "Not enough disk space for update. Free up space and try again.";
        public const string UpdateModServerFailed = "Could not download update from mod server. Try again.";
        public const string UpdateDamaged = "Downloaded update is damaged. Try again.";
        public const string UpdateSwapNotFinished = "Earlier update did not finish. Restart app and try again.";
        public const string UpdateCouldNotWrite = "Could not save update on this device. Try again.";
        public const string UpdateCouldNotStart = "Could not start update. Try again.";
        public const string UpdateDidNotFinish = "App still runs its previous version. Try again.";
        public const string UpdateWorkRunningOnPhone = "Mods are still being synced or installed. Try again when that is done.";
        public const string UpdateSignedWithAnotherKey = "This update cannot install over this app. Tap to view release.";
        public const string UpdateConfirmInstall = "Confirm the install in Android's window.";
        public const string UpdateInstallStopped = "Update was not installed.";

        // What the mod server answered when asked to update itself.
        public const string ModServerUpdating = "Mod server is updating and restarts shortly.";
        public const string ModServerNoNewerZip = "Mod server has no update ready yet. Try again later.";
        public const string ModServerCannotUpdateItself = "Mod server cannot update itself. Update it by hand.";
        public const string ModServerUpdateFailed = "Mod server did not start its update. Try again.";

        /// <summary>
        /// A newer release is available: "Update to v1.2 recommended".
        /// </summary>
        public static string UpdateRecommended(string releaseName) =>
            $"Update to {releaseName} recommended";

        /// <summary>
        /// The release this build is: "Latest: v1.2".
        /// </summary>
        public static string Latest(string releaseName) =>
            $"Latest: {releaseName}";
    }
}
