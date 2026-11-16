using AzurLaneModManager.Databases;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Tests.Support.Catalogs;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.Ships.Data.Tests;

public sealed class ShipCatalogStoreTests
{
    // The catalog's tables as DatabaseSchemas.ShipCatalog's version has them; see TheTablesHaveNotChangedWithoutANewVersion.
    private const int RecordedVersion = 4;
    private const string RecordedTablesFingerprint = "6470E41DE5061EA3";

    [Fact]
    public async Task ANewCatalogHasNoDataVersionAndNoShips()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        ShipData data = await fixture.ShipCatalogStore.GetDataAsync(cancellationToken);
        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        Assert.Equal(string.Empty, data.Version);
        Assert.False(data.HasUnknownValues);
        Assert.Empty(data.Ships);
        Assert.Empty(ships);
    }

    [Fact]
    public async Task StoresTheDataVersionAndTheShipsWithTheirSkinsInIdOrder()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ShipData data = BuildData("2026-10-23", BuildShip(40123, "z23", "z23_g"), BuildShip(30311, "gaoxiong", "gaoxiong_4"));

        await fixture.ShipCatalogStore.ReplaceAsync(data, cancellationToken);
        string version = (await fixture.ShipCatalogStore.GetDataAsync(cancellationToken)).Version;
        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        Assert.Equal("2026-10-23", version);
        Assert.Equal(new[] { 30311, 40123 }, ships.Select(ship => ship.Id));
        Ship takao = ships[0];
        Assert.Equal("Ship 30311", takao.EnglishName);
        Assert.Equal("船 30311", takao.JapaneseName);
        Assert.Equal(new[] { "gaoxiong", "gaoxiong_4" }, takao.Skins.Select(skin => skin.PaintingKey));
        ShipSkin defaultSkin = takao.Skins[0];
        Assert.Equal(303110, defaultSkin.Id);
        Assert.Equal(30311, defaultSkin.ShipId);
        Assert.Equal(ShipSkinKind.Default, defaultSkin.Kind);
        Assert.Equal("Skin gaoxiong", defaultSkin.EnglishName);
        Assert.Null(defaultSkin.JapaneseName);
    }

    [Fact]
    public async Task StoresWhatASkinHasAndItsMainPaintingKey()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Ship ship = BuildShip(30311, "gaoxiong", "gaoxiong_4");
        ShipSkin otherForm = ship.Skins.Single(skin => skin.PaintingKey == "gaoxiong");
        otherForm.Features = [ShipSkinFeature.DualForm, ShipSkinFeature.Live2D];
        otherForm.MainPaintingKey = "gaoxiong_4";

        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("2026-10-23", ship), cancellationToken);
        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        ShipSkin storedSkin = ships[0].Skins[0];
        Assert.Equal([ShipSkinFeature.DualForm, ShipSkinFeature.Live2D], storedSkin.Features);
        Assert.Equal("gaoxiong_4", storedSkin.MainPaintingKey);
        Assert.Empty(ships[0].Skins[1].Features);
        Assert.Null(ships[0].Skins[1].MainPaintingKey);
    }

    [Fact]
    public async Task StoresWhetherASkinHasASpineOffset()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Ship ship = BuildShip(30311, "gaoxiong", "gaoxiong_4");
        ship.Skins.Single(skin => skin.PaintingKey == "gaoxiong").HasSpineOffset = true;

        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("2026-10-23", ship), cancellationToken);
        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        Assert.Equal([true, false], ships[0].Skins.Select(skin => skin.HasSpineOffset));
    }

    [Fact]
    public async Task ReplacingLeavesNothingOfTheDataBefore()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("1", BuildShip(1, "old", "old_2"), BuildShip(2, "kept")), cancellationToken);

        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("2", BuildShip(2, "kept", "kept_2"), BuildShip(3, "new")), cancellationToken);
        string version = (await fixture.ShipCatalogStore.GetDataAsync(cancellationToken)).Version;
        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        Assert.Equal("2", version);
        Assert.Equal(new[] { 2, 3 }, ships.Select(ship => ship.Id));
        Assert.Equal(new[] { "kept", "kept_2" }, ships[0].Skins.Select(skin => skin.PaintingKey));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandsBackTheDataWithWhetherItHadUnknownValues(bool hasUnknownValues)
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ShipData data = BuildData("2026-10-23", BuildShip(1, "a", "a_2"));
        data.HasUnknownValues = hasUnknownValues;

        await fixture.ShipCatalogStore.ReplaceAsync(data, cancellationToken);
        ShipData stored = await fixture.ShipCatalogStore.GetDataAsync(cancellationToken);

        Assert.Equal("2026-10-23", stored.Version);
        Assert.Equal(hasUnknownValues, stored.HasUnknownValues);
        Assert.Equal(new[] { "a", "a_2" }, Assert.Single(stored.Ships).Skins.Select(skin => skin.PaintingKey));
    }

    [Fact]
    public async Task HoldsACurrentCopyOnlyOfItsOwnVersionReadWithoutUnknownValues()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        bool isCurrentWhenEmpty = await fixture.ShipCatalogStore.HoldsCurrentCopyAsync("1", cancellationToken);

        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("1", BuildShip(1, "a")), cancellationToken);
        bool isCurrentOfItsVersion = await fixture.ShipCatalogStore.HoldsCurrentCopyAsync("1", cancellationToken);
        bool isCurrentOfAnotherVersion = await fixture.ShipCatalogStore.HoldsCurrentCopyAsync("2", cancellationToken);
        ShipData withUnknownValues = BuildData("1", BuildShip(1, "a"));
        withUnknownValues.HasUnknownValues = true;
        await fixture.ShipCatalogStore.ReplaceAsync(withUnknownValues, cancellationToken);
        bool isCurrentWithUnknownValues = await fixture.ShipCatalogStore.HoldsCurrentCopyAsync("1", cancellationToken);

        Assert.False(isCurrentWhenEmpty);
        Assert.True(isCurrentOfItsVersion);
        Assert.False(isCurrentOfAnotherVersion);
        Assert.False(isCurrentWithUnknownValues);
    }

    [Fact]
    public async Task TellsTheVersionOfTheDataItHolds()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string versionWhenEmpty = await fixture.ShipCatalogStore.GetVersionAsync(cancellationToken);

        await fixture.ShipCatalogStore.ReplaceAsync(BuildData("2026-10-23", BuildShip(1, "a")), cancellationToken);
        string versionAfterReplacing = await fixture.ShipCatalogStore.GetVersionAsync(cancellationToken);

        Assert.Equal(string.Empty, versionWhenEmpty);
        Assert.Equal("2026-10-23", versionAfterReplacing);
    }

    // The catalog is only ever a copy of the data the Api ships, so a database of another version is simply started anew.
    [Fact]
    public async Task StartsAnewFromADatabaseOfAnotherVersion()
    {
        await using ShipCatalogFixture fixture = new ShipCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Ships (Id INTEGER); INSERT INTO Ships VALUES (1); PRAGMA application_id = {DatabaseSchemas.ShipCatalog.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.ShipCatalog.Version + 1};", cancellationToken);

        IReadOnlyList<Ship> ships = await fixture.ShipCatalogStore.GetShipsAsync(cancellationToken);

        Assert.Empty(ships);
    }

    [Fact]
    public void TheTablesHaveNotChangedWithoutANewVersion()
    {
        string fingerprint = DatabaseTables.Fingerprint<ShipCatalogDbContext>(options => new ShipCatalogDbContext(options));

        Assert.True(fingerprint == RecordedTablesFingerprint, $"The ship catalog's tables changed (now {fingerprint}): raise DatabaseSchemas.ShipCatalog's version, and record both here.");
        Assert.Equal(RecordedVersion, DatabaseSchemas.ShipCatalog.Version);
    }

    private static ShipData BuildData(string version, params Ship[] ships) =>
        new ShipData { Version = version, Ships = ships.ToList() };

    // A ship whose first painting key is its default skin.
    // The skins are handed over last first, so the order they are read back in comes from the store.
    private static Ship BuildShip(int id, params string[] paintingKeys)
    {
        IEnumerable<ShipSkin> skins =
            from index in Enumerable.Range(0, paintingKeys.Length)
            let paintingKey = paintingKeys[index]
            orderby index descending
            select new ShipSkin
            {
                Id = id * 10 + index,
                ShipId = id,
                PaintingKey = paintingKey,
                Kind = index == 0 ? ShipSkinKind.Default : ShipSkinKind.Skin,
                EnglishName = $"Skin {paintingKey}"
            };

        return new Ship { Id = id, EnglishName = $"Ship {id}", JapaneseName = $"船 {id}", Skins = skins.ToList() };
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
