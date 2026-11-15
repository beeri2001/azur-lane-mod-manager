using AzurLaneModManager.ApiContract.Requests.Characters;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Characters;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

public sealed class CharacterSyncTests
{
    [Fact]
    public async Task CopiesTheApisCharactersToThePhoneAndShowsThem()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnApiAsync("1", 990002, 990003);

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("1: 990002, 990003", await fixture.DescribePhoneCharactersAsync());
        Assert.Equal([990002, 990003], fixture.CharacterService.Index.Characters.Select(character => character.Id));
        Assert.Equal(990003, fixture.CharacterService.Index.FindPainting("character_990003")?.CharacterId);
    }

    [Fact]
    public async Task ReplacesThePhonesCharactersWithAnotherVersion()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1, 2);
        await fixture.SetCharactersOnApiAsync("2", 2, 3);

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("2: 2, 3", await fixture.DescribePhoneCharactersAsync());
        Assert.Equal([2, 3], fixture.CharacterService.Index.Characters.Select(character => character.Id));
    }

    [Fact]
    public async Task KeepsThePhonesCharactersOfTheSameVersion()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1);
        await fixture.SetCharactersOnApiAsync("1", 1, 2);

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("1: 1", await fixture.DescribePhoneCharactersAsync());
    }

    [Fact]
    public async Task KeepsThePhonesCharactersWhenTheApiHasNone()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1, 2);

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneCharactersAsync());
    }

    [Theory]
    [InlineData(ConnectionFailurePlatform.Windows)]
    [InlineData(ConnectionFailurePlatform.Android)]
    public async Task KeepsThePhonesCharactersWhenTheApiCannotBeReached(ConnectionFailurePlatform platform)
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1, 2);
        await fixture.SetCharactersOnApiAsync("2", 3);
        fixture.Handler.MakeUnreachable(new GetCharactersRequest(), platform);

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneCharactersAsync());
    }

    [Fact]
    public async Task KeepsThePhonesCharactersWhenTheAnswerIsNotCharacterData()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1, 2);
        await fixture.SetCharactersOnApiAsync("2", 3);
        fixture.Handler.CorruptContent(new GetCharactersRequest());

        await fixture.CharacterSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneCharactersAsync());
    }

    [Fact]
    public async Task LoadingShowsTheCharactersThePhoneKept()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnPhoneAsync("1", 1, 2);

        await fixture.CharacterSyncService.LoadAsync();

        Assert.Equal([1, 2], fixture.CharacterService.Index.Characters.Select(character => character.Id));
        Assert.Empty(fixture.Handler.RequestedPaths);
    }

    [Fact]
    public async Task SyncsWhenTheApisCharactersChanged()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnApiAsync("1", 990003);
        TaskCompletionSource<CharacterIndex> shown = new TaskCompletionSource<CharacterIndex>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = fixture.EventBus.Subscribe<CharactersChanged>(change => shown.TrySetResult(change.Index));

        fixture.EventBus.Publish(new FetchableResourceChanged(fixture.Discovery.Api!, FetchableResourceNames.Characters, "1"));
        CharacterIndex index = await shown.Task.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(990003, Assert.Single(index.Characters).Id);
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task DoesNotSyncWhenAnotherResourceChanged()
    {
        await using CharacterSyncFixture fixture = await CharacterSyncFixture.Factory.StartAsync();
        await fixture.SetCharactersOnApiAsync("1", 990003);

        await fixture.EventBus.PublishAsync(new FetchableResourceChanged(fixture.Discovery.Api!, FetchableResourceNames.Ships, "1"));

        Assert.Empty(fixture.Handler.RequestedPaths);
        Assert.Empty(fixture.HandlerFailures);
    }
}
