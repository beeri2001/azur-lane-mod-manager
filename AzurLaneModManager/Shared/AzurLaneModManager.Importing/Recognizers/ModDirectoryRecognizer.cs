using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory with the bundles of one skin (layout A): one mod, named after the directory without its trailing tags.
/// It comes after the <see cref="MergedDumpRecognizer"/>, which takes the mod directories with several skins.
/// </summary>
internal sealed class ModDirectoryRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;

    internal ModDirectoryRecognizer(ModDirectoryReader modDirectoryReader)
    {
        _modDirectoryReader = modDirectoryReader;
    }

    public void Recognize(DirectoryClaim directory, ShipAndCharacterIndex index, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null || shape.Variants.Count > 0 || shape.Bundles.Count == 0 || !directory.IsUntouched)
            return;

        ScannedDirectory modDirectory = shape.Directory;
        string name = ModNameRules.RemoveTags(modDirectory.Name);
        ScannedFile? preview = _modDirectoryReader.ChoosePreview(modDirectory);

        plan.AddMod(ProposedMod.Factory.Create(name, shape.Bundles, preview?.Path, modDirectory.Path, ModLayout.ModDirectory, modDirectory.Path));

        _modDirectoryReader.ReportUnusedImages(modDirectory, preview, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }
}
