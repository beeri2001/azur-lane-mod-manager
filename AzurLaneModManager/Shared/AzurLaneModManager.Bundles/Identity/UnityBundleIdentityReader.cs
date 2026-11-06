using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// Reads what a Unity bundle says about itself (<see cref="UnityBundleIdentity"/>): its game path, its CAB name, its Unity version, the bundles it depends on and
///  the assets it holds.
/// Only the bundle's AssetBundle object is read, through the type tree the bundle carries, so it works for any Unity version the game uses.
/// A bundle whose blocks are LZ4-compressed is read block by block as needed; an LZMA-compressed one has to be unpacked whole, in memory.
/// </summary>
public sealed class UnityBundleIdentityReader
{
    private const uint CompressionMask = 0x3F;
    private const uint LzmaCompression = 1;

    private readonly UnityBundleSignatureChecker _signatureChecker;

    public UnityBundleIdentityReader(UnityBundleSignatureChecker signatureChecker)
    {
        _signatureChecker = signatureChecker;
    }

    /// <summary>
    /// Read the bundle at <paramref name="path"/>.
    /// A file that is not a bundle, cannot be opened, or cannot be read as a bundle says so in the result; nothing is thrown for the file's content.
    /// </summary>
    public UnityBundleReading Read(string path)
    {
        UnityBundleCheck check = _signatureChecker.Check(path);
        if (check != UnityBundleCheck.Bundle)
            return UnityBundleReading.Factory.NotRead(check == UnityBundleCheck.NotBundle ? UnityBundleRead.NotBundle : UnityBundleRead.Unreadable);

        AssetsManager manager = new AssetsManager();
        try
        {
            return UnityBundleReading.Factory.Read(ReadIdentity(manager, path));
        }
        // A file that ends too early is a damaged bundle, not one that could not be opened.
        catch (Exception exception) when (exception is (IOException and not EndOfStreamException) or UnauthorizedAccessException)
        {
            return UnityBundleReading.Factory.NotRead(UnityBundleRead.Unreadable);
        }
        // The library throws whatever its parsing runs into on a bundle that is cut short or changed by hand, and the file comes from the user: any other failure means
        //  the bundle could not be read.
        catch (Exception)
        {
            return UnityBundleReading.Factory.NotRead(UnityBundleRead.Damaged);
        }
        finally
        {
            manager.UnloadAll(true);
        }
    }

    // The file is opened here and closed on every path: when the library fails while loading a bundle, it has not taken the file over yet, and would leave it open
    //  (and locked) until the garbage collector ran.
    /// <exception cref="InvalidDataException">The bundle holds no Unity file, or its Unity file no AssetBundle object.</exception>
    private static UnityBundleIdentity ReadIdentity(AssetsManager manager, string path)
    {
        using FileStream lazyStream = File.OpenRead(path);
        BundleFileInstance bundle = manager.LoadBundleFile(lazyStream, path, unpackIfPacked: false);
        if (!IsLzmaCompressed(bundle.file))
            return ReadIdentity(manager, bundle);

        manager.UnloadAll(true);
        using FileStream packedStream = File.OpenRead(path);
        return ReadIdentity(manager, manager.LoadBundleFile(packedStream, path, unpackIfPacked: true));
    }

    /// <exception cref="InvalidDataException">The bundle holds no Unity file, or its Unity file no AssetBundle object.</exception>
    private static UnityBundleIdentity ReadIdentity(AssetsManager manager, BundleFileInstance bundle)
    {
        int fileIndex = FindUnityFile(bundle.file);
        AssetsFileInstance file = manager.LoadAssetsFileFromBundle(bundle, fileIndex, loadDeps: false);
        AssetFileInfo assetBundleInfo = file.file.GetAssetsOfType(AssetClassID.AssetBundle).FirstOrDefault()
            ?? throw new InvalidDataException("The bundle's Unity file holds no AssetBundle object.");
        AssetTypeValueField assetBundle = manager.GetBaseField(file, assetBundleInfo);

        IEnumerable<string> dependencyQuery =
            from dependency in assetBundle["m_Dependencies.Array"].Children
            select dependency.AsString;

        // A texture's bundle lists its picture twice, for the texture and for its sprite.
        IEnumerable<string> assetPathQuery =
            (from entry in assetBundle["m_Container.Array"].Children
             select entry["first"].AsString)
            .Distinct();

        List<string> dependencies = dependencyQuery.ToList();
        List<string> assetPaths = assetPathQuery.ToList();

        return new UnityBundleIdentity(assetBundle["m_AssetBundleName"].AsString, file.name, bundle.file.Header.EngineVersion, dependencies, assetPaths);
    }

    private static bool IsLzmaCompressed(AssetBundleFile bundle) =>
        bundle.BlockAndDirInfo.BlockInfos.Any(block => (block.Flags & CompressionMask) == LzmaCompression);

    /// <exception cref="InvalidDataException">The bundle holds no Unity file.</exception>
    private static int FindUnityFile(AssetBundleFile bundle)
    {
        for (int index = 0; index < bundle.BlockAndDirInfo.DirectoryInfos.Count; index++)
        {
            if (bundle.IsAssetsFile(index))
                return index;
        }

        throw new InvalidDataException("The bundle holds no Unity file.");
    }
}
