namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// One node of a type tree, as <see cref="TestBundleWriter"/> stores it.
/// </summary>
internal sealed class TestTypeTreeNode
{
    internal int Level { get; }

    internal string Type { get; }

    internal string Name { get; }

    internal int Size { get; }

    internal int Meta { get; }

    internal bool IsArray { get; }

    internal TestTypeTreeNode(int level, string type, string name, int size, int meta, bool isArray)
    {
        Level = level;
        Type = type;
        Name = name;
        Size = size;
        Meta = meta;
        IsArray = isArray;
    }
}
