using System.Buffers.Binary;
using System.Text;
using AssetsTools.NET;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Writes a small Unity bundle for the tests, with no game files involved: the UnityFS container (format 8) holding one
/// Unity file (version 22, with type trees). The file holds an AssetBundle object (id 1) with the fields the bundle
/// reader uses, any further <see cref="Objects"/>, and refers to the <see cref="Externals"/>; with
/// <see cref="StreamedData"/>, the bundle also holds the file's resource part (".resS"), as Unity stores large textures.
/// The bundle is written uncompressed, or packed by the library as LZ4 or LZMA.
/// </summary>
public sealed class TestBundleWriter
{
    private const int AssetBundleClassId = 142;
    private const int MonoBehaviourClassId = 114;
    private const int SerializedFileFlags = 4;

    public string GamePath { get; init; } = "painting/test_ship";

    public string CabName { get; init; } = "CAB-0123456789abcdef0123456789abcdef";

    public string EngineVersion { get; init; } = "2022.3.51f1";

    public IReadOnlyList<string> Dependencies { get; init; } = ["cab-fedcba9876543210fedcba9876543210"];

    /// <summary>
    /// The container's entries; an asset path may come more than once, as Unity writes a texture and its sprite.
    /// </summary>
    public IReadOnlyList<string> ContainerPaths { get; init; } = ["assets/prefab/painting/test_ship.prefab"];

    /// <summary>
    /// The class of the object with id 1; anything but 142 is a bundle without an AssetBundle object.
    /// </summary>
    public int ClassId { get; init; } = AssetBundleClassId;

    /// <summary>
    /// The objects after the AssetBundle object, with ids other than 1.
    /// </summary>
    public IReadOnlyList<TestObject> Objects { get; init; } = [];

    /// <summary>
    /// The CAB names of the files the objects point into; a pointer's file id is its place here, from 1.
    /// </summary>
    public IReadOnlyList<string> Externals { get; init; } = [];

    /// <summary>
    /// The contents of the file's resource part ("CAB-....resS"), or null for a bundle without one.
    /// </summary>
    public byte[]? StreamedData { get; init; }

    /// <summary>
    /// The path a texture's streamed data names to point into <see cref="StreamedData"/>.
    /// </summary>
    public string StreamedDataPath => $"archive:/{CabName}/{CabName}.resS";

    public string Write(string path, AssetBundleCompressionType compression = AssetBundleCompressionType.None)
    {
        byte[] uncompressed = BuildBundle(BuildUnityFile());
        if (compression == AssetBundleCompressionType.None)
        {
            File.WriteAllBytes(path, uncompressed);
            return path;
        }

        AssetBundleFile bundle = new AssetBundleFile();
        using (AssetsFileReader reader = new AssetsFileReader(new MemoryStream(uncompressed)))
        {
            bundle.Read(reader);
            using AssetsFileWriter writer = new AssetsFileWriter(path);
            bundle.Pack(writer, compression);
        }

        return path;
    }

    // The container: header, the block and directory information (uncompressed, right after the header), one block that
    // holds the Unity file and the resource part after it.
    private byte[] BuildBundle(byte[] unityFile)
    {
        byte[] streamedData = StreamedData ?? [];
        int blockSize = unityFile.Length + streamedData.Length;

        BigEndianWriter info = new BigEndianWriter();
        info.Bytes(new byte[16]);
        info.Int32(1);
        info.UInt32((uint)blockSize);
        info.UInt32((uint)blockSize);
        info.UInt16(0);
        info.Int32(StreamedData is null ? 1 : 2);
        info.Int64(0);
        info.Int64(unityFile.Length);
        info.UInt32(SerializedFileFlags);
        info.CString(CabName);
        if (StreamedData is not null)
        {
            info.Int64(unityFile.Length);
            info.Int64(streamedData.Length);
            info.UInt32(0);
            info.CString($"{CabName}.resS");
        }

        byte[] infoBytes = info.ToArray();

        BigEndianWriter header = new BigEndianWriter();
        header.CString("UnityFS");
        header.UInt32(8);
        header.CString("5.x.x");
        header.CString(EngineVersion);
        int sizePosition = header.Length;
        header.Int64(0);
        header.UInt32((uint)infoBytes.Length);
        header.UInt32((uint)infoBytes.Length);
        header.UInt32(0x40);
        header.Align(16);
        header.Bytes(infoBytes);
        header.Bytes(unityFile);
        header.Bytes(streamedData);

        byte[] bundle = header.ToArray();
        BinaryPrimitives.WriteInt64BigEndian(bundle.AsSpan(sizePosition), bundle.Length);
        return bundle;
    }

    // A Unity file of version 22: the header (big-endian), then the metadata and the objects (little-endian). Each object
    // has a type of its own.
    private byte[] BuildUnityFile()
    {
        List<TestObject> objects = [new TestObject(ClassId, 1, BuildAssetBundle()), .. Objects];
        objects.Sort((first, second) => first.PathId.CompareTo(second.PathId));

        TestDataWriter data = new TestDataWriter();
        List<(int Offset, int Size)> placements = [];
        foreach (TestObject testObject in objects)
        {
            data.Align(8);
            int offset = data.Length;
            testObject.Fields.Write(data);
            placements.Add((offset, data.Length - offset));
        }

        TestDataWriter metadata = new TestDataWriter();
        metadata.CString(EngineVersion);
        metadata.Int32(13);
        metadata.Byte(1);
        metadata.Int32(objects.Count);
        foreach (TestObject testObject in objects)
            WriteType(metadata, testObject);

        metadata.Int32(objects.Count);
        for (int index = 0; index < objects.Count; index++)
        {
            metadata.Align(4);
            metadata.Int64(objects[index].PathId);
            metadata.Int64(placements[index].Offset);
            metadata.UInt32((uint)placements[index].Size);
            metadata.Int32(index);
        }

        metadata.Int32(0);
        metadata.Int32(Externals.Count);
        foreach (string external in Externals)
        {
            metadata.CString("");
            metadata.Bytes(new byte[16]);
            metadata.Int32(0);
            metadata.CString($"archive:/{external}/{external}");
        }

        metadata.Int32(0);
        metadata.CString("");

        const int headerSize = 48;
        int metadataSize = metadata.Length;
        int dataOffset = (headerSize + metadataSize + 15) / 16 * 16;
        int fileSize = dataOffset + data.Length;

        BigEndianWriter file = new BigEndianWriter();
        file.UInt32(0);
        file.UInt32(0);
        file.UInt32(22);
        file.UInt32(0);
        file.Byte(0);
        file.Bytes(new byte[3]);
        file.UInt32((uint)metadataSize);
        file.Int64(fileSize);
        file.Int64(dataOffset);
        file.Int64(0);
        file.Bytes(metadata.ToArray());
        file.Bytes(new byte[dataOffset - file.Length]);
        file.Bytes(data.ToArray());

        return file.ToArray();
    }

    // The fields the identity reader uses: m_Name, m_Container (string to AssetInfo), m_AssetBundleName and
    // m_Dependencies.
    private TestField BuildAssetBundle()
    {
        IEnumerable<TestField> containerQuery =
            from index in Enumerable.Range(0, ContainerPaths.Count)
            select ContainerEntry(ContainerPaths[index], index);

        IEnumerable<TestField> dependencyQuery =
            from dependency in Dependencies
            select TestField.Factory.Text("data", dependency);

        List<TestField> container = containerQuery.ToList();
        List<TestField> dependencies = dependencyQuery.ToList();

        return TestField.Factory.Structure(
            "AssetBundle",
            "Base",
            TestField.Factory.Text("m_Name", GamePath),
            TestField.Factory.Vector("map", "m_Container", ContainerEntry("", 0), container),
            TestField.Factory.Text("m_AssetBundleName", GamePath),
            TestField.Factory.Vector("vector", "m_Dependencies", TestField.Factory.Text("data", ""), dependencies));

        static TestField ContainerEntry(string assetPath, int preloadIndex) =>
            TestField.Factory.Structure(
                "pair",
                "data",
                TestField.Factory.Text("first", assetPath),
                TestField.Factory.Structure("AssetInfo", "second", TestField.Factory.Int("preloadIndex", preloadIndex)));
    }

    // A type: its class, the script hash a MonoBehaviour has, the type hash, and its type tree.
    private static void WriteType(TestDataWriter writer, TestObject testObject)
    {
        writer.Int32(testObject.ClassId);
        writer.Byte(0);
        writer.Int16(-1);
        if (testObject.ClassId == MonoBehaviourClassId)
            writer.Bytes(new byte[16]);

        writer.Bytes(new byte[16]);

        List<TestTypeTreeNode> nodes = [];
        testObject.Fields.AddNodes(nodes, 0);

        // Every type and field name once, each ending in a zero byte; a node points at its names by their offsets.
        IEnumerable<string> nameQuery =
            (from node in nodes
             from text in new[] { node.Type, node.Name }
             select text)
            .Distinct();

        List<string> names = nameQuery.ToList();
        string buffer = string.Concat(names.Select(text => text + "\0"));

        int OffsetOf(string text) =>
            buffer.IndexOf(text + "\0", StringComparison.Ordinal);

        writer.Int32(nodes.Count);
        writer.Int32(Encoding.ASCII.GetByteCount(buffer));
        for (int index = 0; index < nodes.Count; index++)
        {
            TestTypeTreeNode node = nodes[index];
            writer.UInt16(1);
            writer.Byte((byte)node.Level);
            writer.Byte((byte)(node.IsArray ? 1 : 0));
            writer.UInt32((uint)OffsetOf(node.Type));
            writer.UInt32((uint)OffsetOf(node.Name));
            writer.Int32(node.Size);
            writer.Int32(index);
            writer.Int32(node.Meta);
            writer.Int64(0);
        }

        writer.Bytes(Encoding.ASCII.GetBytes(buffer));
        writer.Int32(0);
    }

    private sealed class BigEndianWriter
    {
        private readonly MemoryStream _stream = new MemoryStream();

        public int Length => (int)_stream.Length;

        public byte[] ToArray() =>
            _stream.ToArray();

        public void Byte(byte value) =>
            _stream.WriteByte(value);

        public void Bytes(byte[] value) =>
            _stream.Write(value);

        public void CString(string value)
        {
            Bytes(Encoding.UTF8.GetBytes(value));
            Byte(0);
        }

        public void Align(int size)
        {
            while (_stream.Length % size != 0)
                Byte(0);
        }

        public void UInt16(ushort value) =>
            Write(2, span => BinaryPrimitives.WriteUInt16BigEndian(span, value));

        public void Int32(int value) =>
            Write(4, span => BinaryPrimitives.WriteInt32BigEndian(span, value));

        public void UInt32(uint value) =>
            Write(4, span => BinaryPrimitives.WriteUInt32BigEndian(span, value));

        public void Int64(long value) =>
            Write(8, span => BinaryPrimitives.WriteInt64BigEndian(span, value));

        private void Write(int size, SpanAction write)
        {
            byte[] bytes = new byte[size];
            write(bytes);
            Bytes(bytes);
        }
    }

    private delegate void SpanAction(Span<byte> span);
}
