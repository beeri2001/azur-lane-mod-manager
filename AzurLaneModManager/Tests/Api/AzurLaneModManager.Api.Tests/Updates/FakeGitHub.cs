using System.Net;
using System.Text;

namespace AzurLaneModManager.Api.Tests.Updates;

// Answers set paths of GitHub's API with set answers; any other path is not found.
internal sealed class FakeGitHub : HttpMessageHandler
{
    private readonly Lock _lock = new Lock();
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _answers = [];
    private readonly List<string> _requestedPaths = [];

    public int RequestCount
    {
        get
        {
            lock (_lock)
                return _requestedPaths.Count;
        }
    }

    public IReadOnlyList<string> RequestedPaths
    {
        get
        {
            lock (_lock)
                return _requestedPaths.ToList();
        }
    }

    public void Answer(string path, HttpStatusCode status, string body)
    {
        lock (_lock)
            _answers[path] = (status, body);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath.TrimStart('/'));
        (HttpStatusCode Status, string Body) answer;
        lock (_lock)
        {
            _requestedPaths.Add(path);
            answer = _answers.GetValueOrDefault(path, (HttpStatusCode.NotFound, "{}"));
        }

        HttpResponseMessage response = new HttpResponseMessage(answer.Status)
        {
            Content = new StringContent(answer.Body, Encoding.UTF8, "application/json"),
            RequestMessage = request
        };

        return Task.FromResult(response);
    }
}
