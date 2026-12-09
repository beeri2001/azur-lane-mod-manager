namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// Writes a test face bundle as the game builds one (<see cref="GamePath"/>, "paintingface/" and the painting's name): a texture and a sprite per expression, each
///  sprite named for its expression and showing its whole texture, in the order of <see cref="Expressions"/>.
/// </summary>
public sealed class TestFaceBundleWriter
{
    private const long FirstPathId = 2;

    public string GamePath { get; init; } = "paintingface/test_ship";

    public required IReadOnlyList<(string Name, TestPicture Picture)> Expressions { get; init; }

    /// <summary>
    /// Writes the bundle under <paramref name="directory"/> at its game path, under a CAB name of its own (not the one a painting writer gives that path), and returns
    ///  its path.
    /// </summary>
    public string Write(string directory)
    {
        List<TestObject> objects = [];
        List<string> containerPaths = [];
        for (int index = 0; index < Expressions.Count; index++)
        {
            (string name, TestPicture picture) = Expressions[index];
            long texturePathId = FirstPathId + index * 2;
            objects.Add(TestObject.Factory.Texture(texturePathId, name, picture));
            objects.Add(TestObject.Factory.Sprite(texturePathId + 1, name, texturePathId, 0, 0, picture.Width, picture.Height));
            containerPaths.Add($"assets/{GamePath}/{name}.png");
        }

        TestBundleWriter writer = new TestBundleWriter
        {
            GamePath = GamePath,
            CabName = TestPaintingWriter.CabNameOf($"{GamePath} rebuilt"),
            ContainerPaths = containerPaths,
            Dependencies = [],
            Objects = objects
        };

        string path = Path.Combine(directory, GamePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return writer.Write(path);
    }
}
