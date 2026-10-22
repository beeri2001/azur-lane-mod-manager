using System.Buffers.Binary;
using System.Text;
using AssetsTools.NET;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Writes a small Unity bundle for the tests, with no game files involved: the UnityFS container (format 8) holding one
/// Unity file (version 22, with type trees) with one object, by default an AssetBundle object with the fields the
/// bundle reader uses. The bundle is written uncompressed, or packed by the library as LZ4 or LZMA.
/// </summary>
public sealed class TestBundleWriter
{
    private const int AssetBundleClassId = 142;
    private const int AlignAfter = 0x4000;

    public string GamePath { get; init; } = "painting/test_ship";

    public string CabName { get; init; } = "CAB-0123456789abcdef0123456789abcdef";

    public string EngineVersion { get; init; } = "2022.3.51f1";

    public IReadOnlyList<string> Dependencies { get; init; } = ["cab-fedcba9876543210fedcba9876543210"];

    /// <summary>
    /// The container's entries; an asset path may come more than once, as Unity writes a texture and its sprite.
    /// </summary>
    public IReadOnlyList<string> ContainerPaths { get; init; } = ["assets/prefab/painting/test_ship.prefab"];

    /// <summary>
    /// The class of the one object; anything but 142 is a bundle without an AssetBundle object.
    /// </summary>
    public int ClassId { get; init; } = AssetBundleClassId;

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

    // The container: header, the block and directory information (uncompressed, right after the header), one block.
    private byte[] BuildBundle(byte[] unityFile)
    {
        BigEndianWriter info = new BigEndianWriter();
        info.Bytes(new byte[16]);
        info.Int32(1);
        info.UInt32((uint)unityFile.Length);
        info.UInt32((uint)unityFile.Length);
        info.UInt16(0);
        info.Int32(1);
        info.Int64(0);
        info.Int64(unityFile.Length);
        info.UInt32(4);
        info.CString(CabName);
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

        byte[] bundle = header.ToArray();
        BinaryPrimitives.WriteInt64BigEndian(bundle.AsSpan(sizePosition), bundle.Length);
        return bundle;
    }

    // A Unity file of version 22: the header (big-endian), then the metadata and the object (little-endian).
    private byte[] BuildUnityFile()
    {
        byte[] objectData = BuildObject();

        LittleEndianWriter metadata = new LittleEndianWriter();
        metadata.CString(EngineVersion);
        metadata.Int32(13);
        metadata.Byte(1);
        metadata.Int32(1);
        metadata.Int32(ClassId);
        metadata.Byte(0);
        metadata.Int16(-1);
        metadata.Bytes(new byte[16]);
        WriteTypeTree(metadata);
        metadata.Int32(0);
        metadata.Int32(1);
        metadata.Align(4);
        metadata.Int64(1);
        metadata.Int64(0);
        metadata.UInt32((uint)objectData.Length);
        metadata.Int32(0);
        metadata.Int32(0);
        metadata.Int32(0);
        metadata.Int32(0);
        metadata.CString("");

        const int headerSize = 48;
        int metadataSize = metadata.Length;
        int dataOffset = (headerSize + metadataSize + 15) / 16 * 16;
        int fileSize = dataOffset + objectData.Length;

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
        file.Bytes(objectData);

        return file.ToArray();
    }

    // The object, in the order of the type tree's fields.
    private byte[] BuildObject()
    {
        LittleEndianWriter data = new LittleEndianWriter();
        data.UnityString(GamePath);
        data.Int32(ContainerPaths.Count);
        for (int index = 0; index < ContainerPaths.Count; index++)
        {
            data.UnityString(ContainerPaths[index]);
            data.Int32(index);
        }

        data.UnityString(GamePath);
        data.Int32(Dependencies.Count);
        foreach (string dependency in Dependencies)
            data.UnityString(dependency);

        return data.ToArray();
    }

    // The fields the reader uses, as Unity describes them: m_Name, m_Container (string to AssetInfo), m_AssetBundleName
    // and m_Dependencies. Every string is an array of chars, aligned after.
    private static void WriteTypeTree(LittleEndianWriter writer)
    {
        List<(int Level, string Type, string Name, int Size, int Meta, bool IsArray)> nodes = [(0, "AssetBundle", "Base", -1, 0, false)];
        AddString(1, "m_Name");
        nodes.Add((1, "map", "m_Container", -1, 0, false));
        nodes.Add((2, "Array", "Array", -1, AlignAfter, true));
        nodes.Add((3, "int", "size", 4, 0, false));
        nodes.Add((3, "pair", "data", -1, 0, false));
        AddString(4, "first");
        nodes.Add((4, "AssetInfo", "second", -1, 0, false));
        nodes.Add((5, "int", "preloadIndex", 4, 0, false));
        AddString(1, "m_AssetBundleName");
        nodes.Add((1, "vector", "m_Dependencies", -1, 0, false));
        nodes.Add((2, "Array", "Array", -1, AlignAfter, true));
        nodes.Add((3, "int", "size", 4, 0, false));
        AddString(3, "data");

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
            (int level, string type, string name, int size, int meta, bool isArray) = nodes[index];
            writer.UInt16(1);
            writer.Byte((byte)level);
            writer.Byte((byte)(isArray ? 1 : 0));
            writer.UInt32((uint)OffsetOf(type));
            writer.UInt32((uint)OffsetOf(name));
            writer.Int32(size);
            writer.Int32(index);
            writer.Int32(meta);
            writer.Int64(0);
        }

        writer.Bytes(Encoding.ASCII.GetBytes(buffer));

        void AddString(int level, string name)
        {
            nodes.Add((level, "string", name, -1, 0, false));
            nodes.Add((level + 1, "Array", "Array", -1, AlignAfter, true));
            nodes.Add((level + 2, "int", "size", 4, 0, false));
            nodes.Add((level + 2, "char", "data", 1, 0, false));
        }
    }

    private class EndianWriter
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
    }

    private sealed class BigEndianWriter : EndianWriter
    {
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

    private sealed class LittleEndianWriter : EndianWriter
    {
        public void Int16(short value) =>
            Bytes(BitConverter.GetBytes(value));

        public void UInt16(ushort value) =>
            Bytes(BitConverter.GetBytes(value));

        public void Int32(int value) =>
            Bytes(BitConverter.GetBytes(value));

        public void UInt32(uint value) =>
            Bytes(BitConverter.GetBytes(value));

        public void Int64(long value) =>
            Bytes(BitConverter.GetBytes(value));

        // A Unity string: its length, its bytes, aligned to 4.
        public void UnityString(string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            Int32(bytes.Length);
            Bytes(bytes);
            Align(4);
        }
    }

    private delegate void SpanAction(Span<byte> span);
}
