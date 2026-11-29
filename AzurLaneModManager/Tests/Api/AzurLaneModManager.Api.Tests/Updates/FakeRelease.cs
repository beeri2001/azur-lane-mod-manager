using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace AzurLaneModManager.Api.Tests.Updates;

// A release with files: its description, tag commit and file list as a fake GitHub gives them, and its files as the fake download host serves them.
internal sealed class FakeRelease
{
    private const string FileListName = "release-files.json";

    private readonly FakeGitHub _gitHub;
    private readonly FakeDownloads _downloads;
    private readonly string _repository;

    public FakeRelease(FakeGitHub gitHub, FakeDownloads downloads, string repository)
    {
        _gitHub = gitHub;
        _downloads = downloads;
        _repository = repository;
    }

    // Where the download host serves a file of the release with tag.
    public string DownloadPath(string tag, string name) =>
        $"{_repository}/releases/download/{tag}/{name}";

    public void Answer(string tag, string commit, params (string Kind, string Name, byte[] Content)[] files)
    {
        string listedFiles = string.Join(",", files.Select(file => ListedFile(file.Kind, file.Name, file.Content)));
        string fileList = $$$"""{"format":1,"commit":"{{{commit}}}","files":{{{{listedFiles}}}}}""";
        byte[] fileListContent = Encoding.UTF8.GetBytes(fileList);
        IEnumerable<string> assets = files.Select(file => Asset(tag, file.Name, file.Content)).Prepend(Asset(tag, FileListName, fileListContent));

        _gitHub.Answer(DownloadPath(tag, FileListName), HttpStatusCode.OK, fileList);
        _gitHub.Answer($"repos/{_repository}/releases/latest", HttpStatusCode.OK,
            $$"""{"tag_name":"{{tag}}","name":"First release","html_url":"https://github.com/{{_repository}}/releases/tag/{{tag}}","published_at":"2026-10-21T12:00:00Z","assets":[{{string.Join(",", assets)}}]}""");
        _gitHub.Answer($"repos/{_repository}/commits/{tag}", HttpStatusCode.OK, $$"""{"sha":"{{commit}}"}""");
        foreach ((string _, string name, byte[] content) in files)
            _downloads.Serve(DownloadPath(tag, name), content);
    }

    public static string Sha256(byte[] content) =>
        Convert.ToHexStringLower(SHA256.HashData(content));

    private static string ListedFile(string kind, string name, byte[] content) =>
        $"\"{kind}\":" + $$$"""{"name":"{{{name}}}","size":{{{content.Length}}},"hashes":{"sha256":"{{{Sha256(content)}}}"}}""";

    private string Asset(string tag, string name, byte[] content) =>
        $$"""{"name":"{{name}}","size":{{content.Length}},"browser_download_url":"https://github.com/{{DownloadPath(tag, name)}}","digest":"sha256:{{Sha256(content)}}"}""";
}
