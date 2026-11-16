namespace AzurLaneModManager.Databases;

/// <summary>
/// Every kind of database of the apps, kept together so their ids and versions are in one place.
/// A recreated database (<see cref="SchemaChangeHandling.Recreate"/>) raises its version whenever its tables change shape, also through a type of another project
///  they store; its tests record its tables with their version and fail when the tables change without a new one.
/// A migrated database (<see cref="SchemaChangeHandling.Migrate"/>) keeps the last version it had before its migrations, and gets a migration whenever its tables
///  change ("dotnet ef migrations add" on its project); its tests fail when the model changes without one.
/// </summary>
public static class DatabaseSchemas
{
    /// <summary>
    /// The mod catalog: the Api's (the source of truth) and the phone's copy of it, migrated (see the Migrations directory of Mods.Data).
    /// The versions before the migrations:
    /// <list type="bullet">
    /// <item>1: first version.</item>
    /// <item>2: added the mod's subcategory.</item>
    /// <item>3: the drafts tables, and the shared metadata as the base of mods and drafts (the mod columns did not change, but the model did).</item>
    /// <item>4: removed the install state's DesiredInstalled (dead: nothing ever read it once install state became phone-only).</item>
    /// <item>5: the preview's placement and the card image on a mod, the card image on a draft.</item>
    /// <item>6: the preview's placement on a draft.</item>
    /// <item>7: the files an install wrote, with the install state.</item>
    /// <item>8: removed the character, skin and skin file tables and the mod file's link to a skin file (never filled; the ships get a database of their own).</item>
    /// <item>9: the ids of a mod's ships instead of the free-text ship or character, on mods and drafts.</item>
    /// <item>10: the unused files of mods and drafts; the tables of the first migration.</item>
    /// </list>
    /// </summary>
    public static readonly DatabaseSchema ModCatalog = new DatabaseSchema("mod catalog", 0x414C4D43, 10);

    /// <summary>
    /// The desktop app's failed uploads, migrated (see the Migrations directory of DesktopApp.Uploads.Data).
    /// The versions before the migrations:
    /// <list type="bullet">
    /// <item>1: first version.</item>
    /// <item>2: a failed upload goes by its proposal's id, and keeps which mod server holds the draft it left.</item>
    /// <item>3: the draft says whether a card image follows.</item>
    /// <item>4: the draft's preview placement.</item>
    /// <item>5: a mod in the suite's own format keeps its missing files and which of its files changed since the export.</item>
    /// <item>6: a mod keeps which files were named otherwise than their bundles and which were left out, and no longer a chosen game directory.</item>
    /// <item>7: whether a mod's preview was created from its bundles.</item>
    /// <item>8: the ids of the draft's ships instead of the free-text ship or character.</item>
    /// <item>9: the paths of the draft's unused files.</item>
    /// <item>10: the unused files a mod's directory holds, whether the draft announces them or not.</item>
    /// <item>11: where each unused file is on disk (an exported mod keeps them in its unused directory); the tables of the first migration.</item>
    /// </list>
    /// </summary>
    public static readonly DatabaseSchema FailedUploads = new DatabaseSchema("failed uploads", 0x414C4655, 11);

    /// <summary>
    /// The game's ships and their skins: the Api's copy, filled again from the ship data it fetches, and the phone's copy of the Api's; recreated.
    /// <list type="bullet">
    /// <item>1: first version.</item>
    /// <item>2: what a skin has, and its main painting key.</item>
    /// <item>3: whether a skin has a Spine offset.</item>
    /// <item>4: whether the data had values the build that read it did not know.</item>
    /// </list>
    /// </summary>
    public static readonly DatabaseSchema ShipCatalog = new DatabaseSchema("ship catalog", 0x414C5348, 4);

    /// <summary>
    /// The game's characters that are not ships, with their paintings and outfits: the Api's copy, filled again from the character data it fetches, and the phone's
    ///  copy of the Api's; recreated.
    /// <list type="bullet">
    /// <item>1: first version.</item>
    /// </list>
    /// </summary>
    public static readonly DatabaseSchema CharacterCatalog = new DatabaseSchema("character catalog", 0x414C4348, 1);
}
