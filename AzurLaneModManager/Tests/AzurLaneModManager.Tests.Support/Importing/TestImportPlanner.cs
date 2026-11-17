using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Tests.Support.Importing;

/// <summary>
/// An <see cref="ImportPlanner"/> as a test plans with it, with the test ships and characters (<see cref="TestShipsAndCharacters"/>) or a test's own ships.
/// </summary>
public static class TestImportPlanner
{
    public static ImportPlanner Create() =>
        new ImportPlanner(TestShipsAndCharacters.CreateService());

    /// <summary>
    /// A planner that knows only <paramref name="ships"/>, without any character.
    /// </summary>
    public static ImportPlanner Create(ShipIndex ships) =>
        new ImportPlanner(TestShipsAndCharacters.CreateService(ships));
}
