using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory with variants (layout B): every variant becomes a mod of its own, named "mod (variant)". Game
/// directories directly in the mod directory are the base variant, named after the mod alone. A variant without an image
/// of its own uses the mod directory's preview.
/// </summary>
internal sealed class VariantsRecognizer : IDirectoryRecognizer
{
    private readonly ModDirectoryReader _modDirectoryReader;
    private readonly LooseBundleRecognizer _looseBundleRecognizer;

    internal VariantsRecognizer(ModDirectoryReader modDirectoryReader, LooseBundleRecognizer looseBundleRecognizer)
    {
        _modDirectoryReader = modDirectoryReader;
        _looseBundleRecognizer = looseBundleRecognizer;
    }

    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null || shape.Variants.Count == 0 || !directory.IsUntouched)
            return;

        ScannedDirectory modDirectory = shape.Directory;
        string name = ModNameRules.RemoveTags(modDirectory.Name);
        ScannedFile? modDirectoryPreview = _modDirectoryReader.ChoosePreview(modDirectory);
        bool isModDirectoryPreviewUsed = false;

        if (shape.Bundles.Count > 0)
        {
            plan.AddMod(CreateVariant(name, shape, modDirectoryPreview, modDirectory));
            isModDirectoryPreviewUsed = true;
        }

        foreach (ModDirectoryShape variant in shape.Variants)
        {
            ScannedDirectory variantDirectory = variant.Directory;
            if (variant.Bundles.Count == 0)
            {
                plan.AddIssue(variantDirectory.Path, ImportIssueReason.NoBundles);
                continue;
            }

            ScannedFile? variantPreview = _modDirectoryReader.ChoosePreview(variantDirectory);
            if (variantPreview is null)
                isModDirectoryPreviewUsed = true;

            plan.AddMod(CreateVariant($"{name} ({variantDirectory.Name})", variant, variantPreview ?? modDirectoryPreview, modDirectory));
            _modDirectoryReader.ReportUnusedImages(variantDirectory, variantPreview, plan);
            _modDirectoryReader.ReportLeftovers(variant, plan);
            ProposeBundlesDirectlyIn(variantDirectory, plan);
        }

        _modDirectoryReader.ReportUnusedImages(modDirectory, isModDirectoryPreviewUsed ? modDirectoryPreview : null, plan);
        _modDirectoryReader.ReportLeftovers(shape, plan);
        directory.ClaimAllButBundles();
    }

    private static ProposedMod CreateVariant(string name, ModDirectoryShape shape, ScannedFile? preview, ScannedDirectory modDirectory) =>
        ProposedMod.Factory.Create(name, shape.Bundles, preview?.Path, shape.Directory.Path, ModLayout.Variant, modDirectory.Path);

    // A bundle directly in a variant directory is in no game directory: a loose bundle, like one directly in the mod
    // directory. The variant directory is claimed as a whole, so the loose bundle recognizer never sees it by itself.
    private void ProposeBundlesDirectlyIn(ScannedDirectory variantDirectory, ImportPlanBuilder plan)
    {
        IEnumerable<ScannedFile> query =
            from file in variantDirectory.Files
            where file.Kind == FileKind.Bundle
            select file;

        List<ScannedFile> looseBundles = query.ToList();

        foreach (ScannedFile looseBundle in looseBundles)
            _looseBundleRecognizer.ProposeLooseBundle(looseBundle, variantDirectory.Path, plan);
    }
}
