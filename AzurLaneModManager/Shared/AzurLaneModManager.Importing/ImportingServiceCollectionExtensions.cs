using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Readers;
using AzurLaneModManager.Importing.Recognizers;
using AzurLaneModManager.Importing.Scanning;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.ShipsAndCharacters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AzurLaneModManager.Importing;

public static class ImportingServiceCollectionExtensions
{
    /// <summary>
    /// Register the <see cref="ImportPlanner"/> and the parts it plans with.
    /// The parts of other projects that it needs are registered too, unless the app already has them; the ships and characters
    ///  (<see cref="ShipAndCharacterService"/>) are the app's own.
    /// </summary>
    public static IServiceCollection AddImporting(this IServiceCollection services)
    {
        services.TryAddSingleton<UnityBundleSignatureChecker>();
        services.TryAddSingleton<UnityBundleIdentityReader>();
        services.TryAddSingleton<ModDirectoryLayout>();
        services.TryAddSingleton<ModMetadataFileReader>();
        services.TryAddSingleton<BundleNameParser>();
        services.TryAddSingleton<PaintingGroupFinder>();
        services.TryAddSingleton<ShipOrCharacterFinder>();

        services.TryAddSingleton<DirectoryScanner>();
        services.TryAddSingleton<ScannedBundleReader>();
        services.TryAddSingleton<ModDirectoryReader>();
        services.TryAddSingleton<BundleGrouper>();
        services.TryAddSingleton<SplitModImageMatcher>();
        services.TryAddSingleton<MetadataFileRecognizer>();
        services.TryAddSingleton<DirectoryWithoutBundlesRecognizer>();
        services.TryAddSingleton<VariantsRecognizer>();
        services.TryAddSingleton<MergedDumpRecognizer>();
        services.TryAddSingleton<WrappedModDirectoryRecognizer>();
        services.TryAddSingleton<ModDirectoryRecognizer>();
        services.TryAddSingleton<LooseGameDirectoryRecognizer>();
        services.TryAddSingleton<LooseBundleRecognizer>();
        services.TryAddSingleton<InvalidGameFileFilter>();
        services.TryAddSingleton<MixedTypeModSplitter>();
        services.TryAddSingleton<OrphanPreviewReporter>();
        services.TryAddSingleton<UnusedFileFinder>();
        services.TryAddSingleton<SkinNameAdder>();
        services.TryAddSingleton(CreateImportPlanner);

        return services;

        static ImportPlanner CreateImportPlanner(IServiceProvider provider) =>
            new ImportPlanner(
                provider.GetRequiredService<ShipAndCharacterService>(),
                provider.GetRequiredService<DirectoryScanner>(),
                provider.GetRequiredService<ScannedBundleReader>(),
                provider.GetRequiredService<MetadataFileRecognizer>(),
                provider.GetRequiredService<DirectoryWithoutBundlesRecognizer>(),
                provider.GetRequiredService<VariantsRecognizer>(),
                provider.GetRequiredService<MergedDumpRecognizer>(),
                provider.GetRequiredService<WrappedModDirectoryRecognizer>(),
                provider.GetRequiredService<ModDirectoryRecognizer>(),
                provider.GetRequiredService<LooseGameDirectoryRecognizer>(),
                provider.GetRequiredService<LooseBundleRecognizer>(),
                provider.GetRequiredService<InvalidGameFileFilter>(),
                provider.GetRequiredService<MixedTypeModSplitter>(),
                provider.GetRequiredService<OrphanPreviewReporter>(),
                provider.GetRequiredService<UnusedFileFinder>(),
                provider.GetRequiredService<ShipOrCharacterFinder>(),
                provider.GetRequiredService<SkinNameAdder>());
    }
}
