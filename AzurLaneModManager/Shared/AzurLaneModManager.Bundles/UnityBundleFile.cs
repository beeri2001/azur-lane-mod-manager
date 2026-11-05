using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;

namespace AzurLaneModManager.Bundles;

/// <summary>
/// One bundle opened for its pictures: unpacked whole (a texture's data can be anywhere in it), with its Unity file's
/// objects read through the type trees the bundle carries. Disposing it closes the file.
/// </summary>
internal sealed class UnityBundleFile : IDisposable
{
    private const int FloatFormat = 0;
    private const int PositionChannel = 0;
    private const int FirstUvChannel = 4;
    private const int UInt16IndexFormat = 0;

    // The bytes of one part of a vertex channel, by Unity's vertex format (2019 and later).
    private static readonly IReadOnlyDictionary<int, int> FormatSizes = new Dictionary<int, int>
    {
        [0] = 4,
        [1] = 2,
        [2] = 1,
        [3] = 1,
        [4] = 2,
        [5] = 2,
        [6] = 1,
        [7] = 1,
        [8] = 2,
        [9] = 2,
        [10] = 4,
        [11] = 4
    };

    private readonly FileStream _stream;
    private readonly AssetsManager _manager;
    private readonly BundleFileInstance _bundle;
    private readonly AssetsFileInstance _file;

    /// <summary>
    /// The name of the bundle's Unity file, by which other bundles point into it.
    /// </summary>
    internal string CabName => _file.name;

    private UnityBundleFile(FileStream stream, AssetsManager manager, BundleFileInstance bundle, AssetsFileInstance file)
    {
        _stream = stream;
        _manager = manager;
        _bundle = bundle;
        _file = file;
    }

    public void Dispose()
    {
        _manager.UnloadAll(true);
        _stream.Dispose();
    }

    /// <summary>
    /// The objects of one class (<paramref name="classId"/>), each with its id.
    /// </summary>
    internal IReadOnlyList<(long PathId, AssetTypeValueField Fields)> GetObjects(AssetClassID classId)
    {
        IEnumerable<(long PathId, AssetTypeValueField Fields)> query =
            from info in _file.file.GetAssetsOfType(classId)
            select (info.PathId, _manager.GetBaseField(_file, info));

        return query.ToList();
    }

    /// <exception cref="InvalidDataException">The file holds no object with this id.</exception>
    internal AssetTypeValueField GetObject(long pathId)
    {
        AssetFileInfo info = _file.file.GetAssetInfo(pathId) ?? throw new InvalidDataException($"The bundle holds no object {pathId}.");
        return _manager.GetBaseField(_file, info);
    }

    internal AssetClassID GetClass(long pathId) =>
        (AssetClassID)(_file.file.GetAssetInfo(pathId)?.TypeId ?? 0);

    /// <summary>
    /// The CAB name of the file a pointer's file id names: this file's own for 0, an external's otherwise.
    /// </summary>
    /// <exception cref="InvalidDataException">The file has no external with that number.</exception>
    internal string GetCabName(int fileId)
    {
        if (fileId == 0)
            return CabName;

        if (fileId < 0 || fileId > _file.file.Metadata.Externals.Count)
            throw new InvalidDataException($"The bundle has no external file {fileId}.");

        // "archive:/CAB-.../CAB-..." names the Unity file inside the bundle that holds it.
        string pathName = _file.file.Metadata.Externals[fileId - 1].PathName;
        return pathName[(pathName.LastIndexOf('/') + 1)..];
    }

    /// <summary>
    /// The picture of the texture with this id, top row first, its data read from the object or the bundle's resource
    /// part.
    /// </summary>
    /// <exception cref="InvalidDataException">Its data is not there, or its format cannot be decoded.</exception>
    internal UnityPicture ReadTexture(long pathId)
    {
        AssetTypeValueField texture = GetObject(pathId);
        int width = texture["m_Width"].AsInt;
        int height = texture["m_Height"].AsInt;
        int format = texture["m_TextureFormat"].AsInt;
        byte[] data = ReadTextureData(texture);

        TextureFile decoder = new TextureFile { m_Width = width, m_Height = height, m_TextureFormat = format };
        byte[]? bottomUp = decoder.DecodeTextureRaw(data, false);
        if (bottomUp is null || bottomUp.Length < width * height * 4)
            throw new InvalidDataException($"The texture's format {format} cannot be decoded.");

        int rowSize = width * 4;
        byte[] pixels = new byte[width * height * 4];
        for (int row = 0; row < height; row++)
            Array.Copy(bottomUp, row * rowSize, pixels, (height - 1 - row) * rowSize, rowSize);

        return new UnityPicture(width, height, pixels);
    }

    /// <summary>
    /// The mesh with this id: its positions and first UVs, and its triangles.
    /// </summary>
    /// <exception cref="InvalidDataException">Its positions or UVs are not floats in the first stream.</exception>
    internal (List<UnityMeshVertex> Vertices, List<int> Indices) ReadMesh(long pathId)
    {
        AssetTypeValueField mesh = GetObject(pathId);
        AssetTypeValueField vertexData = mesh["m_VertexData"];
        int vertexCount = vertexData["m_VertexCount"].AsInt;
        List<AssetTypeValueField> channels = vertexData["m_Channels.Array"].Children;
        byte[] data = vertexData["m_DataSize"].AsByteArray;
        if (channels.Count <= FirstUvChannel)
            throw new InvalidDataException("The mesh has no UVs.");

        AssetTypeValueField positionChannel = channels[PositionChannel];
        AssetTypeValueField uvChannel = channels[FirstUvChannel];
        if (!IsFloatInFirstStream(positionChannel) || !IsFloatInFirstStream(uvChannel))
            throw new InvalidDataException("The mesh's positions or UVs are not floats in the first stream.");

        int stride = 0;
        foreach (AssetTypeValueField channel in channels)
        {
            int dimension = channel["dimension"].AsInt & 0xF;
            if (channel["stream"].AsInt == 0 && dimension > 0)
                stride += dimension * FormatSizes.GetValueOrDefault(channel["format"].AsInt, 4);
        }

        int positionOffset = positionChannel["offset"].AsInt;
        int uvOffset = uvChannel["offset"].AsInt;
        if (vertexCount * stride > data.Length)
            throw new InvalidDataException("The mesh's vertex data is shorter than its vertices.");

        List<UnityMeshVertex> vertices = [];
        for (int index = 0; index < vertexCount; index++)
        {
            int at = index * stride;
            vertices.Add(new UnityMeshVertex(
                BitConverter.ToSingle(data, at + positionOffset),
                BitConverter.ToSingle(data, at + positionOffset + 4),
                BitConverter.ToSingle(data, at + uvOffset),
                BitConverter.ToSingle(data, at + uvOffset + 4)));
        }

        byte[] indexBytes = mesh["m_IndexBuffer.Array"].AsByteArray;
        bool isUInt16 = mesh["m_IndexFormat"].IsDummy || mesh["m_IndexFormat"].AsInt == UInt16IndexFormat;
        int indexSize = isUInt16 ? 2 : 4;
        List<int> indices = [];
        for (int at = 0; at + indexSize <= indexBytes.Length; at += indexSize)
        {
            int index = isUInt16 ? BitConverter.ToUInt16(indexBytes, at) : (int)BitConverter.ToUInt32(indexBytes, at);
            if (index >= vertexCount)
                throw new InvalidDataException("The mesh names a vertex it does not have.");

            indices.Add(index);
        }

        return (vertices, indices);
    }

    private static bool IsFloatInFirstStream(AssetTypeValueField channel) =>
        channel["stream"].AsInt == 0 && channel["format"].AsInt == FloatFormat && (channel["dimension"].AsInt & 0xF) >= 2;

    // In the object, or in the bundle's resource part (".resS"), which the bundle holds next to its Unity file.
    private byte[] ReadTextureData(AssetTypeValueField texture)
    {
        byte[] inlineData = texture["image data"].AsByteArray;
        if (inlineData.Length > 0)
            return inlineData;

        AssetTypeValueField streamData = texture["m_StreamData"];
        long offset = streamData["offset"].AsLong;
        int size = streamData["size"].AsInt;
        string path = streamData["path"].AsString;
        string entryName = path[(path.LastIndexOf('/') + 1)..];
        AssetBundleDirectoryInfo entry = _bundle.file.BlockAndDirInfo.DirectoryInfos.FirstOrDefault(info => info.Name == entryName)
            ?? throw new InvalidDataException($"The bundle holds no '{entryName}' for its texture's data.");
        if (offset + size > entry.DecompressedSize)
            throw new InvalidDataException("The texture's data lies outside the bundle's resource part.");

        AssetsFileReader reader = _bundle.file.DataReader;
        reader.Position = entry.Offset + offset;
        return reader.ReadBytes(size);
    }

    public static class Factory
    {
        /// <summary>
        /// Opens the bundle at <paramref name="path"/> and the first Unity file in it. The file is opened here and closed
        /// on every failure: the library would leave it open (and locked) when it fails while loading a bundle.
        /// </summary>
        /// <exception cref="IOException">The file could not be opened.</exception>
        /// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
        /// <exception cref="InvalidDataException">The bundle holds no Unity file.</exception>
        internal static UnityBundleFile Open(string path)
        {
            FileStream stream = File.OpenRead(path);
            AssetsManager manager = new AssetsManager();
            try
            {
                BundleFileInstance bundle = manager.LoadBundleFile(stream, path, unpackIfPacked: true);
                AssetsFileInstance file = manager.LoadAssetsFileFromBundle(bundle, FindUnityFile(bundle.file), loadDeps: false);
                return new UnityBundleFile(stream, manager, bundle, file);
            }
            catch
            {
                manager.UnloadAll(true);
                stream.Dispose();
                throw;
            }
        }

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
}
