using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Edits a mod on the mod server in steps, as an upload does (<see cref="ModDraftClient"/>): start the edit with the mod as it should be afterwards, send the files
///  that get new content and the new preview, then commit it, which changes the mod in the catalog; or cancel it, which leaves the mod as it was.
/// The mod server keeps an edit in memory only, so one is lost when it restarts.
/// It also copies a mod under another name, and deletes one.
/// </summary>
public sealed class ModEditClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ModEditClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Start editing the mod with <paramref name="modId"/> on <paramref name="api"/>: <paramref name="start"/> holds all of its metadata, the files it keeps and those
    ///  that will be sent, and what happens to its preview.
    /// The mod stays as it is until the edit is committed.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: the mod is already being edited, another mod or a draft has the name, or what an earlier edit lost to a restart left
    ///  could not be deleted; <see cref="ModServerRefusal.NotFound"/>: there is no such mod; <see cref="ModServerRefusal.Invalid"/>: the metadata is not valid, the mod
    ///  would have no files, a kept file is not one of the mod's, a file is kept twice, announced twice or both kept and uploaded, a file path is not valid, or the
    ///  preview change is not known.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task StartAsync(DiscoveredApi api, Guid modId, ModEditStart start, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new StartModEditRequest(modId, start), cancellationToken);
    }

    /// <summary>
    /// Send the new content of one of the files the edit announced, at its game path <paramref name="targetPath"/>.
    /// Sending a file again replaces it.
    /// Returns what the mod server stored, with the hash of what it received.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the edit did not announce the file;
    /// <see cref="ModServerRefusal.Conflict"/>: the edit is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited, or it was deleted.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not an edit's file.</exception>
    public async Task<ModEditFile> UploadFileAsync(DiscoveredApi api, Guid modId, string targetPath, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModEditFileRequest(modId, targetPath, content), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModEditFile>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no file.");
    }

    /// <summary>
    /// Send the content of one of the unused files the edit announced as uploaded, at its <paramref name="path"/> inside the mod's directory.
    /// Sending a file again replaces it.
    /// Returns what the mod server stored, with the hash of what it received.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the edit did not announce the file;
    /// <see cref="ModServerRefusal.Conflict"/>: the edit is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited, or it was deleted.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not an edit's unused file.</exception>
    public async Task<ModEditUnusedFile> UploadUnusedFileAsync(DiscoveredApi api, Guid modId, string path, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModEditUnusedFileRequest(modId, path, content), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModEditUnusedFile>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no unused file.");
    }

    /// <summary>
    /// Send the new preview image of an edit that replaces the preview (<see cref="ModPreviewChange.Replace"/>).
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the edit does not replace the preview, or it is not an image the mod server takes;
    ///  <see cref="ModServerRefusal.Conflict"/>: the edit is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited, or it was deleted.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UploadPreviewAsync(DiscoveredApi api, Guid modId, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModEditPreviewRequest(modId, content), cancellationToken);
    }

    /// <summary>
    /// Send the new card image of an edit that replaces the card image (<see cref="ModEditStart.CardImageChange"/> is <see cref="ModPreviewChange.Replace"/>).
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the edit does not replace the card image, or it is not an image the mod server takes;
    ///  <see cref="ModServerRefusal.Conflict"/>: the edit is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited, or it was deleted.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UploadCardImageAsync(DiscoveredApi api, Guid modId, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModEditCardImageRequest(modId, content), cancellationToken);
    }

    /// <summary>
    /// Finish an edit whose files and preview have all arrived: the mod server changes the mod's files and its catalog entry, with a new revision.
    /// The mods in <paramref name="agreedGroupOverlaps"/> leave their group when the mod now changes the same game files.
    /// Returns the changed mod.
    /// When the commit is refused as a conflict the edit stays open, and it can be sent again.
    /// </summary>
    /// <exception cref="ModGroupOverlapException">Other mods would have to leave a group, which <paramref name="agreedGroupOverlaps"/> does not have.</exception>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: something announced has not arrived, the name was taken in the meantime, the directory for the new name is in use, a
    ///  file could not be changed (in use), or the edit is busy; <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited, or it was deleted meanwhile, which
    ///  ends the edit.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a mod.</exception>
    public async Task<Mod> CommitAsync(
        DiscoveredApi api, Guid modId, IReadOnlyList<ModGroupOverlap> agreedGroupOverlaps, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _sender.SendAsync(api, new CommitModEditRequest(modId, agreedGroupOverlaps), cancellationToken);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            IReadOnlyList<ModGroupOverlap> groupOverlaps = ReadGroupOverlaps(exception.Answer);
            if (groupOverlaps.Count > 0)
                throw new ModGroupOverlapException(groupOverlaps);

            throw;
        }

        using (response)
        {
            return await response.Content.ReadFromJsonAsync<Mod>(_jsonOptions, cancellationToken)
                ?? throw new JsonException("The answer held no mod.");
        }
    }

    /// <summary>
    /// Give up an edit: the mod server deletes what it received, and the mod stays as it was.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: the edit is busy receiving or committing, or what it received could not be deleted;
    ///  <see cref="ModServerRefusal.NotFound"/>: the mod is not being edited.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task CancelAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new CancelModEditRequest(modId), cancellationToken);
    }

    /// <summary>
    /// Copy the mod with <paramref name="modId"/> as a new mod named <paramref name="name"/>: the mod server copies its files and preview itself.
    /// Returns the copy, a mod of its own with its first revision.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: another mod or a draft has the name, or the files could not be copied; <see cref="ModServerRefusal.NotFound"/>: there
    ///  is no such mod; <see cref="ModServerRefusal.Invalid"/>: the name is empty.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a mod.</exception>
    public async Task<Mod> DuplicateAsync(DiscoveredApi api, Guid modId, string name, CancellationToken cancellationToken)
    {
        ModDuplicate duplicate = new ModDuplicate { Name = name };
        using HttpResponseMessage response = await _sender.SendAsync(api, new DuplicateModRequest(modId, duplicate), cancellationToken);

        return await response.Content.ReadFromJsonAsync<Mod>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no mod.");
    }

    /// <summary>
    /// Delete the mod with <paramref name="modId"/>: its files, then its catalog entry.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: a file could not be deleted (in use, for example while a phone downloads it), and the mod stays;
    ///  <see cref="ModServerRefusal.NotFound"/>: there is no such mod.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task DeleteAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new DeleteModRequest(modId), cancellationToken);
    }

    // The overlaps a refused commit's answer names; none when it was refused for another reason, or its answer says nothing readable.
    private IReadOnlyList<ModGroupOverlap> ReadGroupOverlaps(string answer)
    {
        try
        {
            return JsonSerializer.Deserialize<CommitRefusal>(answer, _jsonOptions)?.GroupOverlaps ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    // What the app reads of a refused commit's answer (see CommitModEditRequest).
    private sealed class CommitRefusal
    {
        public List<ModGroupOverlap>? GroupOverlaps { get; set; }
    }
}
