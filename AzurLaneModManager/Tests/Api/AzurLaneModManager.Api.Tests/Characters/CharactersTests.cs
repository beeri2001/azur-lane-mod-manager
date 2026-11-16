using System.Text;
using AzurLaneModManager.Api.Characters;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Characters;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Characters;

public sealed class CharactersTests
{
    [Fact]
    public async Task IsTheFetchableResourceCharactersJson()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        CharacterCatalogService service = host.Services.GetRequiredService<CharacterCatalogService>();

        Assert.Equal("characters.json", service.FileName);
    }

    [Fact]
    public async Task ServesNoCharactersBeforeAnyWereFetched()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        CharacterData served = await GetCharactersAsync(host);

        Assert.Equal(string.Empty, served.Version);
        Assert.Empty(served.Characters);
    }

    [Fact]
    public async Task ServesTheCharactersOfAFetchedFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        bool isStored = await ApplyAsync(host, BuildJson("2026-11-15", 990003, 990002));
        CharacterData served = await GetCharactersAsync(host);

        Assert.True(isStored);
        Assert.Equal("2026-11-15", served.Version);
        Assert.Equal([990002, 990003], served.Characters.Select(character => character.Id));
        Character character = served.Characters[0];
        Assert.Equal("Character 990002", character.EnglishName);
        Assert.Equal("character_990002", character.MainPaintingKey);
        CharacterPainting painting = Assert.Single(character.Paintings);
        Assert.Equal("character_990002", painting.PaintingKey);
        Assert.Equal(990002, painting.CharacterId);
        CharacterOutfit outfit = Assert.Single(character.Outfits);
        Assert.Equal("character_990002_2", outfit.PaintingKey);
        Assert.Equal(990002, outfit.CharacterId);
    }

    [Fact]
    public async Task ReplacesItsCharactersWithAnotherVersion()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1, 2));

        bool isStored = await ApplyAsync(host, BuildJson("2", 2, 3));
        CharacterData served = await GetCharactersAsync(host);

        Assert.True(isStored);
        Assert.Equal("2", served.Version);
        Assert.Equal([2, 3], served.Characters.Select(character => character.Id));
    }

    [Fact]
    public async Task KeepsItsCharactersWhenTheVersionIsTheSame()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        bool isStored = await ApplyAsync(host, BuildJson("1", 1, 2));
        CharacterData served = await GetCharactersAsync(host);

        Assert.False(isStored);
        Assert.Equal(1, Assert.Single(served.Characters).Id);
    }

    [Fact]
    public async Task RefusesAFileThatIsNotCharacterDataAndKeepsItsCharacters()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        Exception? exception = await Record.ExceptionAsync(() => ApplyAsync(host, "<html>not character data</html>"));
        CharacterData served = await GetCharactersAsync(host);

        Assert.IsType<InvalidDataException>(exception);
        Assert.Equal("1", served.Version);
        Assert.Equal(1, Assert.Single(served.Characters).Id);
    }

    [Fact]
    public async Task RefusesAFileOfANewerFormatAsTooNewAndKeepsItsCharacters()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await ApplyAsync(host, BuildJson("1", 1));

        Exception? exception = await Record.ExceptionAsync(() => ApplyAsync(host, $$"""{ "format": {{CharacterDataReader.HighestFormat + 1}}, "version": "2", "characters": [] }"""));
        CharacterData served = await GetCharactersAsync(host);

        FetchableResourceTooNewException tooNew = Assert.IsType<FetchableResourceTooNewException>(exception);
        Assert.Equal("characters.json", tooNew.FileName);
        Assert.Equal("1", served.Version);
        Assert.Equal(1, Assert.Single(served.Characters).Id);
    }

    private static async Task<bool> ApplyAsync(ApiTestHost host, string json)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(json));

        return await host.Services.GetRequiredService<CharacterCatalogService>().ApplyAsync(content, TestContext.Current.CancellationToken);
    }

    private static async Task<CharacterData> GetCharactersAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetCharactersRequest());

        return await ApiTestHost.ReadJsonAsync<CharacterData>(response);
    }

    // Character data with one painting and one outfit per character, named after the character's id.
    private static string BuildJson(string version, params int[] characterIds)
    {
        IEnumerable<string> characters =
            from characterId in characterIds
            select $$"""{ "id": {{characterId}}, "englishName": "Character {{characterId}}", "mainPaintingKey": "character_{{characterId}}", "paintings": [ { "paintingKey": "character_{{characterId}}" } ], "outfits": [ { "paintingKey": "character_{{characterId}}_2" } ] }""";

        return $$"""{ "version": "{{version}}", "characters": [ {{string.Join(", ", characters)}} ] }""";
    }
}
