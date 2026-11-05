using System.Net;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class CancelTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task ForgetsTheDraftAndDeletesWhatArrived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Cancelled mod");
        Guid modId = await testMod.StartDraftAsync(host);
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, testMod.Files.Keys.First());
        string modDirectory = host.GetModDirectory(modId, testMod.Start.Name);
        bool directoryExistedBefore = Directory.Exists(modDirectory);

        using HttpResponseMessage cancelResponse = await host.SendAsync(new CancelModDraftRequest(modId));
        using HttpResponseMessage secondCancelResponse = await host.SendAsync(new CancelModDraftRequest(modId));

        Assert.True(directoryExistedBefore);
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);
        Assert.False(Directory.Exists(modDirectory));
        Assert.Empty(await host.GetDraftsAsync());
        Assert.Equal(HttpStatusCode.NotFound, secondCancelResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesToCancelWhileAFileIsStillBeingReceived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ModDraftService drafts = host.Services.GetRequiredService<ModDraftService>();
        TestMod testMod = TestMod.Factory.Create("Mod being received", fileCount: 1);
        Guid modId = await testMod.StartDraftAsync(host);
        string targetPath = testMod.Files.Keys.Single();
        await using GatedStream file = new GatedStream(testMod.Files[targetPath]);

        Task<ModDraftFile> receiving = drafts.SaveFileAsync(modId, targetPath, file, cancellationToken);
        await file.ReadingStarted.WaitAsync(WaitTimeout, cancellationToken);
        ModDraftException refusal = await Assert.ThrowsAsync<ModDraftException>(CancelAsync);
        file.GoOn();
        await receiving.WaitAsync(WaitTimeout, cancellationToken);

        Assert.Equal(StatusCodes.Status409Conflict, refusal.StatusCode);
        Assert.Single(await host.GetDraftsAsync());

        Task CancelAsync() =>
            drafts.CancelAsync(modId, cancellationToken);
    }
}
