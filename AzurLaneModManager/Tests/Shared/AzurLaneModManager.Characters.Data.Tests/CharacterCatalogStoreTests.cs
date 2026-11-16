using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Databases;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.Characters.Data.Tests;

public sealed class CharacterCatalogStoreTests
{
    // The catalog's tables as DatabaseSchemas.CharacterCatalog's version has them; see TheTablesHaveNotChangedWithoutANewVersion.
    private const int RecordedVersion = 1;
    private const string RecordedTablesFingerprint = "CC6704B644634D64";

    [Fact]
    public async Task ANewCatalogHasNoDataVersionAndNoCharacters()
    {
        await using CharacterCatalogFixture fixture = new CharacterCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        CharacterData data = await fixture.CharacterCatalogStore.GetDataAsync(cancellationToken);
        IReadOnlyList<Character> characters = await fixture.CharacterCatalogStore.GetCharactersAsync(cancellationToken);
        string version = await fixture.CharacterCatalogStore.GetVersionAsync(cancellationToken);

        Assert.Equal(string.Empty, data.Version);
        Assert.Empty(data.Characters);
        Assert.Empty(characters);
        Assert.Equal(string.Empty, version);
    }

    [Fact]
    public async Task StoresTheVersionAndTheCharactersInIdOrderWithTheirPaintingsAndOutfitsInKeyOrder()
    {
        await using CharacterCatalogFixture fixture = new CharacterCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        List<Character> characters = TestCharacters.CreateCharacters();
        characters.Reverse();
        characters[0].Paintings.Reverse();

        await fixture.CharacterCatalogStore.ReplaceAsync(new CharacterData { Version = "2026-11-15", Characters = characters }, cancellationToken);
        CharacterData data = await fixture.CharacterCatalogStore.GetDataAsync(cancellationToken);
        string version = await fixture.CharacterCatalogStore.GetVersionAsync(cancellationToken);

        Assert.Equal("2026-11-15", data.Version);
        Assert.Equal("2026-11-15", version);
        Assert.Equal([TestCharacters.TB, TestCharacters.Explorer], data.Characters.Select(character => character.Id));
        Character explorer = data.Characters[1];
        Assert.Equal("Explorer", explorer.EnglishName);
        Assert.Equal("スカベンジャー", explorer.JapaneseName);
        Assert.Equal("tansuozhe1_1", explorer.MainPaintingKey);
        Assert.Equal(["tansuozhe1_1", "tansuozhe1_2", "tansuozhe21_1", "tansuozhe21_2"], explorer.Paintings.Select(painting => painting.PaintingKey));
        Assert.All(explorer.Paintings, painting => Assert.Equal(TestCharacters.Explorer, painting.CharacterId));
        CharacterOutfit outfit = Assert.Single(explorer.Outfits);
        Assert.Equal("tansuozhe_2", outfit.PaintingKey);
        Assert.Equal("Closeness on a Holiday", outfit.EnglishName);
        Assert.Equal(TestCharacters.Explorer, outfit.CharacterId);
    }

    [Fact]
    public async Task ReplacingLeavesNothingOfTheDataBefore()
    {
        await using CharacterCatalogFixture fixture = new CharacterCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.CharacterCatalogStore.ReplaceAsync(new CharacterData { Version = "1", Characters = TestCharacters.CreateCharacters() }, cancellationToken);
        Character explorer = TestCharacters.CreateCharacters()[1];
        explorer.Paintings.RemoveAt(3);
        explorer.Outfits.Clear();

        await fixture.CharacterCatalogStore.ReplaceAsync(new CharacterData { Version = "2", Characters = [explorer] }, cancellationToken);
        CharacterData data = await fixture.CharacterCatalogStore.GetDataAsync(cancellationToken);

        Assert.Equal("2", data.Version);
        Character storedExplorer = Assert.Single(data.Characters);
        Assert.Equal(["tansuozhe1_1", "tansuozhe1_2", "tansuozhe21_1"], storedExplorer.Paintings.Select(painting => painting.PaintingKey));
        Assert.Empty(storedExplorer.Outfits);
    }

    // The catalog is only ever a copy of the data the Api ships, so a database of another version is simply started anew.
    [Fact]
    public async Task StartsAnewFromADatabaseOfAnotherVersion()
    {
        await using CharacterCatalogFixture fixture = new CharacterCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Characters (Id INTEGER); INSERT INTO Characters VALUES (1); PRAGMA application_id = {DatabaseSchemas.CharacterCatalog.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.CharacterCatalog.Version + 1};", cancellationToken);

        IReadOnlyList<Character> characters = await fixture.CharacterCatalogStore.GetCharactersAsync(cancellationToken);

        Assert.Empty(characters);
    }

    [Fact]
    public void TheTablesHaveNotChangedWithoutANewVersion()
    {
        string fingerprint = DatabaseTables.Fingerprint<CharacterCatalogDbContext>(options => new CharacterCatalogDbContext(options));

        Assert.True(fingerprint == RecordedTablesFingerprint, $"The character catalog's tables changed (now {fingerprint}): raise DatabaseSchemas.CharacterCatalog's version, and record both here.");
        Assert.Equal(RecordedVersion, DatabaseSchemas.CharacterCatalog.Version);
    }

    private static async Task ExecuteAsync(string databasePath, string sql, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
