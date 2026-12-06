using AzurLaneModManager.Characters;
using AzurLaneModManager.Importing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Ships;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support.Importing;

/// <summary>
/// An <see cref="ImportPlanner"/> as a test plans with it, with the test ships and characters (<see cref="TestShipsAndCharacters"/>) or a test's own ships.
/// It is built from the registrations the apps use (<see cref="ImportingServiceCollectionExtensions.AddImporting"/>).
/// </summary>
public static class TestImportPlanner
{
    public static ImportPlanner Create() =>
        Create(TestShipsAndCharacters.CreateService());

    /// <summary>
    /// A planner that knows <paramref name="ships"/> and a character none of the test's files paint (<see cref="TestCharacters.OtherCharacterIndex"/>), so a
    ///  painting of <see cref="TestCharacters"/>' characters is one of a character the list does not know.
    /// </summary>
    public static ImportPlanner Create(ShipIndex ships) =>
        Create(ships, TestCharacters.OtherCharacterIndex);

    /// <summary>
    /// A planner that knows <paramref name="ships"/> and <paramref name="characters"/>.
    /// </summary>
    public static ImportPlanner Create(ShipIndex ships, CharacterIndex characters) =>
        Create(TestShipsAndCharacters.CreateService(ships, characters));

    private static ImportPlanner Create(ShipAndCharacterService shipAndCharacterService)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(shipAndCharacterService);
        services.AddImporting();

        // The provider is not disposed: none of the planner's parts holds anything to release.
        ServiceProvider provider = services.BuildServiceProvider();
        return provider.GetRequiredService<ImportPlanner>();
    }
}
