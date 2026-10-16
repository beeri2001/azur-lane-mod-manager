namespace AzurLaneModManager.AzurLaneFiles;

/// <summary>
/// Reads the output of Android's "dumpsys activity processes" for one app. Each process has an entry that starts with a
/// line like "*APP* UID 10050 ProcessRecord{a4a02fa 4821:com.YoStarEN.AzurLane/u0a50}"; its details follow, indented
/// further, and an open app lists its screens there under "Activities:" as "- ActivityRecord{... com.YoStarEN.AzurLane/...}".
/// </summary>
public static class AndroidProcessDump
{
    private const string ProcessEntryStart = "*APP*";
    private const string ProcessRecordStart = "ProcessRecord{";
    private const string ActivityRecordStart = "- ActivityRecord{";

    /// <summary>
    /// Whether the main process of <paramref name="packageName"/> has activities, according to <paramref name="dump"/>.
    /// Only the process's own entry counts; other parts of the dump list activities too.
    /// </summary>
    /// <param name="dump">The output of "dumpsys activity processes" for the app.</param>
    /// <param name="packageName">The app's package name, which is also the name of its main process.</param>
    public static AppProcessActivities ReadActivities(string dump, string packageName)
    {
        string processMarker = $":{packageName}/";
        string activityMarker = $" {packageName}/";
        string[] lines = dump.Replace("\r", string.Empty).Split('\n');
        bool isEntryFound = false;

        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            string trimmedLine = line.TrimStart();
            if (!trimmedLine.StartsWith(ProcessEntryStart, StringComparison.Ordinal))
                continue;

            if (!trimmedLine.Contains(ProcessRecordStart, StringComparison.Ordinal) || !trimmedLine.Contains(processMarker, StringComparison.Ordinal))
                continue;

            isEntryFound = true;
            if (HasActivityInEntry(lines, index, activityMarker))
                return AppProcessActivities.HasActivities;
        }

        return isEntryFound ? AppProcessActivities.NoActivities : AppProcessActivities.NotRecognised;
    }

    // The entry's details are the lines after its first one that are indented further; the next line that is not ends it.
    private static bool HasActivityInEntry(string[] lines, int entryIndex, string activityMarker)
    {
        int entryIndent = GetIndent(lines[entryIndex]);

        for (int index = entryIndex + 1; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.Trim().Length == 0)
                continue;

            if (GetIndent(line) <= entryIndent)
                return false;

            string trimmedLine = line.TrimStart();
            if (trimmedLine.StartsWith(ActivityRecordStart, StringComparison.Ordinal) && trimmedLine.Contains(activityMarker, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static int GetIndent(string line) =>
        line.Length - line.TrimStart().Length;
}
