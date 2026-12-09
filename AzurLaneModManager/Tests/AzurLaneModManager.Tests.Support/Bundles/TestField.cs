namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// A field of an object in a test bundle, with its value: the writer takes both the object's type tree (the fields as Unity describes them) and its data from it,
///  so the two always agree.
/// Only the fields a reader uses need to be there.
/// </summary>
public sealed class TestField
{
    private const int AlignAfterMeta = 0x4000;

    // The size Unity's type tree gives each kind of value.
    private static readonly Dictionary<string, int> ValueSizes = new Dictionary<string, int>
    {
        ["int"] = 4,
        ["SInt64"] = 8,
        ["float"] = 4,
        ["UInt8"] = 1,
        ["bool"] = 1
    };

    private readonly TestFieldKind _kind;
    private readonly object? _value;
    private readonly IReadOnlyList<TestField> _children;
    private readonly TestField? _elementTemplate;
    private readonly bool _isAligned;

    public string Type { get; }

    public string Name { get; }

    private TestField(TestFieldKind kind, string type, string name, object? value, IReadOnlyList<TestField> children, TestField? elementTemplate, bool isAligned)
    {
        _kind = kind;
        Type = type;
        Name = name;
        _value = value;
        _children = children;
        _elementTemplate = elementTemplate;
        _isAligned = isAligned;
    }

    /// <summary>
    /// Adds this field's type tree nodes, at <paramref name="level"/> and below.
    /// </summary>
    internal void AddNodes(List<TestTypeTreeNode> nodes, int level)
    {
        switch (_kind)
        {
            case TestFieldKind.Value:
                nodes.Add(new TestTypeTreeNode(level, Type, Name, ValueSizes[Type], _isAligned ? AlignAfterMeta : 0, false));
                break;

            case TestFieldKind.Text:
                nodes.Add(new TestTypeTreeNode(level, "string", Name, -1, 0, false));
                nodes.Add(new TestTypeTreeNode(level + 1, "Array", "Array", -1, AlignAfterMeta, true));
                nodes.Add(new TestTypeTreeNode(level + 2, "int", "size", 4, 0, false));
                nodes.Add(new TestTypeTreeNode(level + 2, "char", "data", 1, 0, false));
                break;

            case TestFieldKind.TypelessData:
                nodes.Add(new TestTypeTreeNode(level, "TypelessData", Name, -1, AlignAfterMeta, true));
                nodes.Add(new TestTypeTreeNode(level + 1, "int", "size", 4, 0, false));
                nodes.Add(new TestTypeTreeNode(level + 1, "UInt8", "data", 1, 0, false));
                break;

            case TestFieldKind.Vector:
                nodes.Add(new TestTypeTreeNode(level, Type, Name, -1, 0, false));
                nodes.Add(new TestTypeTreeNode(level + 1, "Array", "Array", -1, AlignAfterMeta, true));
                nodes.Add(new TestTypeTreeNode(level + 2, "int", "size", 4, 0, false));
                _elementTemplate!.AddNodes(nodes, level + 2);
                break;

            case TestFieldKind.Structure:
                nodes.Add(new TestTypeTreeNode(level, Type, Name, -1, _isAligned ? AlignAfterMeta : 0, false));
                foreach (TestField child in _children)
                    child.AddNodes(nodes, level + 1);

                break;
        }
    }

    /// <summary>
    /// Writes this field's value, little-endian, aligned as its nodes say.
    /// </summary>
    internal void Write(TestDataWriter writer)
    {
        switch (_kind)
        {
            case TestFieldKind.Value:
                WriteValue(writer);
                break;

            case TestFieldKind.Text:
                writer.UnityString((string)_value!);
                break;

            case TestFieldKind.TypelessData:
                byte[] bytes = (byte[])_value!;
                writer.Int32(bytes.Length);
                writer.Bytes(bytes);
                writer.Align(4);
                break;

            case TestFieldKind.Vector:
                writer.Int32(_children.Count);
                foreach (TestField element in _children)
                    element.Write(writer);

                writer.Align(4);
                break;

            case TestFieldKind.Structure:
                foreach (TestField child in _children)
                    child.Write(writer);

                if (_isAligned)
                    writer.Align(4);

                break;
        }
    }

    private void WriteValue(TestDataWriter writer)
    {
        switch (Type)
        {
            case "int":
                writer.Int32((int)_value!);
                break;

            case "SInt64":
                writer.Int64((long)_value!);
                break;

            case "float":
                writer.Float((float)_value!);
                break;

            default:
                writer.Byte((byte)_value!);
                break;
        }

        if (_isAligned)
            writer.Align(4);
    }

    private enum TestFieldKind
    {
        #region Fields without children

        Value = 10,
        Text = 11,
        TypelessData = 12,

        #endregion

        #region Fields with children

        Vector = 20,
        Structure = 21

        #endregion
    }

    public static class Factory
    {
        public static TestField Int(string name, int value) =>
            new TestField(TestFieldKind.Value, "int", name, value, [], null, false);

        public static TestField Long(string name, long value) =>
            new TestField(TestFieldKind.Value, "SInt64", name, value, [], null, false);

        public static TestField Float(string name, float value) =>
            new TestField(TestFieldKind.Value, "float", name, value, [], null, false);

        /// <summary>
        /// A one-byte value, aligned after as Unity aligns a byte field of its own; not within a list of bytes or a structure of bytes (<paramref name="isAligned"/>
        ///  false), which Unity packs.
        /// </summary>
        public static TestField Byte(string name, byte value, bool isAligned = true) =>
            new TestField(TestFieldKind.Value, "UInt8", name, value, [], null, isAligned);

        public static TestField Bool(string name, bool value) =>
            new TestField(TestFieldKind.Value, "bool", name, value ? (byte)1 : (byte)0, [], null, true);

        public static TestField Text(string name, string value) =>
            new TestField(TestFieldKind.Text, "string", name, value, [], null, false);

        /// <summary>
        /// Raw bytes, as a texture's image data or a mesh's vertex data are stored.
        /// </summary>
        public static TestField TypelessData(string name, byte[] value) =>
            new TestField(TestFieldKind.TypelessData, "TypelessData", name, value, [], null, false);

        /// <summary>
        /// A list of <paramref name="elements"/> of the type <paramref name="template"/> has (its value is not written).
        /// </summary>
        public static TestField Vector(string type, string name, TestField template, IReadOnlyList<TestField> elements) =>
            new TestField(TestFieldKind.Vector, type, name, null, elements, template, false);

        public static TestField Structure(string type, string name, params TestField[] children) =>
            new TestField(TestFieldKind.Structure, type, name, null, children, null, false);

        /// <summary>
        /// A pointer to an object: in this file (<paramref name="fileId"/> 0) or in the external file with that number.
        /// </summary>
        public static TestField Pointer(string name, int fileId, long pathId) =>
            Structure("PPtr<Object>", name, Int("m_FileID", fileId), Long("m_PathID", pathId));

        public static TestField Vector2(string name, float x, float y) =>
            Structure("Vector2f", name, Float("x", x), Float("y", y));

        public static TestField Vector3(string name, float x, float y, float z) =>
            Structure("Vector3f", name, Float("x", x), Float("y", y), Float("z", z));

        public static TestField Quaternion(string name, float x, float y, float z, float w) =>
            Structure("Quaternionf", name, Float("x", x), Float("y", y), Float("z", z), Float("w", w));

        public static TestField Color(string name, float red, float green, float blue, float alpha) =>
            Structure("ColorRGBA", name, Float("r", red), Float("g", green), Float("b", blue), Float("a", alpha));

        public static TestField Rectangle(string name, float x, float y, float width, float height) =>
            Structure("Rectf", name, Float("x", x), Float("y", y), Float("width", width), Float("height", height));
    }
}
