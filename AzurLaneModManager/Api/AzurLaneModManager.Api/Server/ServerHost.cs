using System.Diagnostics.CodeAnalysis;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// What the program the server runs in can do, as that program tells it (<see cref="ApiServer.Factory"/>).
/// </summary>
public sealed class ServerHost
{
    /// <summary>
    /// The kind of release file the program updates itself from (<see cref="ReleaseFileKinds"/>); null when it cannot update itself.
    /// </summary>
    public string? UpdateFileKind { get; }

    /// <summary>
    /// Whether the program follows an update request (<see cref="ServerUpdateService"/>).
    /// Only a program of a release does: the tray program with its launcher one directory up, and on Linux the Api on its own, started by its start script
    ///  (<see cref="StandaloneRelease"/>).
    /// </summary>
    [MemberNotNullWhen(true, nameof(UpdateFileKind))]
    public bool CanUpdateItself => UpdateFileKind is not null;

    /// <param name="updateFileKind">The kind of release file the program updates itself from, or null when it cannot update itself.</param>
    public ServerHost(string? updateFileKind)
    {
        UpdateFileKind = updateFileKind;
    }
}
