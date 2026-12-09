namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// One object of a test bundle: its class (Unity's class id), its id in the file, and its fields (<see cref="TestField"/>, the root being the object itself).
/// </summary>
public sealed class TestObject
{
    public int ClassId { get; }

    public long PathId { get; }

    public TestField Fields { get; }

    public TestObject(int classId, long pathId, TestField fields)
    {
        ClassId = classId;
        PathId = pathId;
        Fields = fields;
    }

    /// <summary>
    /// The objects of a painting, with the fields the painting reader uses, as Unity and the game store them.
    /// </summary>
    public static class Factory
    {
        private const int GameObjectClassId = 1;
        private const int Texture2DClassId = 28;
        private const int MeshClassId = 43;
        private const int AnimationClipClassId = 74;
        private const int AnimationClassId = 111;
        private const int MonoBehaviourClassId = 114;
        private const int SpriteClassId = 213;
        private const int RectTransformClassId = 224;
        private const int CanvasGroupClassId = 225;
        private const int Rgba32Format = 4;
        private const int FloatFormat = 0;
        private const int ChannelCount = 14;
        private const int PositionChannel = 0;
        private const int FirstUvChannel = 4;

        /// <summary>
        /// A texture of the <paramref name="picture"/>, RGBA32, stored bottom row first as Unity stores it: in the object, or, with <paramref name="streamedDataPath"/>, in
        ///  the bundle's resource part at offset 0.
        /// </summary>
        public static TestObject Texture(long pathId, string name, TestPicture picture, string? streamedDataPath = null)
        {
            byte[] bottomUp = FlipRows(picture);
            byte[] inlineData = streamedDataPath is null ? bottomUp : [];
            TestField fields = TestField.Factory.Structure(
                "Texture2D",
                "Base",
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Int("m_Width", picture.Width),
                TestField.Factory.Int("m_Height", picture.Height),
                TestField.Factory.Int("m_TextureFormat", Rgba32Format),
                TestField.Factory.TypelessData("image data", inlineData),
                TestField.Factory.Structure(
                    "StreamingInfo",
                    "m_StreamData",
                    TestField.Factory.Long("offset", 0),
                    TestField.Factory.Int("size", streamedDataPath is null ? 0 : bottomUp.Length),
                    TestField.Factory.Text("path", streamedDataPath ?? "")));

            return new TestObject(Texture2DClassId, pathId, fields);
        }

        /// <summary>
        /// The picture's pixels as a texture stores them, bottom row first, for a bundle's resource part.
        /// </summary>
        public static byte[] FlipRows(TestPicture picture)
        {
            int rowSize = picture.Width * 4;
            byte[] flipped = new byte[picture.Pixels.Length];
            for (int row = 0; row < picture.Height; row++)
                Array.Copy(picture.Pixels, row * rowSize, flipped, (picture.Height - 1 - row) * rowSize, rowSize);

            return flipped;
        }

        /// <summary>
        /// A sprite: the part of the texture <paramref name="texturePathId"/> (in the same file) it shows, in pixels from the texture's bottom-left corner.
        /// </summary>
        public static TestObject Sprite(long pathId, string name, long texturePathId, float x, float y, float width, float height) =>
            new TestObject(SpriteClassId, pathId, TestField.Factory.Structure(
                "Sprite",
                "Base",
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Rectangle("m_Rect", x, y, width, height),
                TestField.Factory.Structure("SpriteRenderData", "m_RD", TestField.Factory.Pointer("texture", 0, texturePathId))));

        /// <summary>
        /// A trimmed sprite of <paramref name="width"/> by <paramref name="height"/>, of which the texture <paramref name="texturePathId"/> holds only a part: the
        ///  <paramref name="part"/> of the texture, placed at <paramref name="offsetX"/>, <paramref name="offsetY"/> from the sprite's bottom-left corner.
        /// </summary>
        public static TestObject TrimmedSprite(
            long pathId,
            string name,
            long texturePathId,
            float width,
            float height,
            (float X, float Y, float Width, float Height) part,
            float offsetX,
            float offsetY) =>
            new TestObject(SpriteClassId, pathId, TestField.Factory.Structure(
                "Sprite",
                "Base",
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Rectangle("m_Rect", 0, 0, width, height),
                TestField.Factory.Structure(
                    "SpriteRenderData",
                    "m_RD",
                    TestField.Factory.Pointer("texture", 0, texturePathId),
                    TestField.Factory.Rectangle("textureRect", part.X, part.Y, part.Width, part.Height),
                    TestField.Factory.Vector2("textureRectOffset", offsetX, offsetY))));

        /// <summary>
        /// A mesh of triangles (three <paramref name="indices"/> each, 16-bit) over <paramref name="vertices"/>, each a position in the sprite's raw size (bottom-left
        ///  origin) and its UV in the texture; stored as Unity stores them, float positions (with z) and UVs interleaved in the first stream.
        /// </summary>
        public static TestObject Mesh(long pathId, string name, IReadOnlyList<(float X, float Y, float U, float V)> vertices, IReadOnlyList<int> indices)
        {
            const int positionSize = 12;
            TestDataWriter vertexData = new TestDataWriter();
            foreach ((float x, float y, float u, float v) in vertices)
            {
                vertexData.Float(x);
                vertexData.Float(y);
                vertexData.Float(0);
                vertexData.Float(u);
                vertexData.Float(v);
            }

            TestDataWriter indexData = new TestDataWriter();
            foreach (int index in indices)
                indexData.UInt16((ushort)index);

            IEnumerable<TestField> channelQuery =
                from channel in Enumerable.Range(0, ChannelCount)
                select Channel(
                    channel == PositionChannel ? 0 : channel == FirstUvChannel ? positionSize : 0,
                    channel == PositionChannel ? 3 : channel == FirstUvChannel ? 2 : 0);

            IEnumerable<TestField> indexQuery =
                from indexByte in indexData.ToArray()
                select TestField.Factory.Byte("data", indexByte, isAligned: false);

            List<TestField> channels = channelQuery.ToList();
            List<TestField> indexBytes = indexQuery.ToList();

            TestField fields = TestField.Factory.Structure(
                "Mesh",
                "Base",
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Int("m_IndexFormat", 0),
                TestField.Factory.Vector("vector", "m_IndexBuffer", TestField.Factory.Byte("data", 0, isAligned: false), indexBytes),
                TestField.Factory.Structure(
                    "VertexData",
                    "m_VertexData",
                    TestField.Factory.Int("m_VertexCount", vertices.Count),
                    TestField.Factory.Vector("vector", "m_Channels", Channel(0, 0), channels),
                    TestField.Factory.TypelessData("m_DataSize", vertexData.ToArray())));

            return new TestObject(MeshClassId, pathId, fields);

            static TestField Channel(int offset, int dimension) =>
                TestField.Factory.Structure(
                    "ChannelInfo",
                    "data",
                    TestField.Factory.Byte("stream", 0, isAligned: false),
                    TestField.Factory.Byte("offset", (byte)offset, isAligned: false),
                    TestField.Factory.Byte("format", FloatFormat, isAligned: false),
                    TestField.Factory.Byte("dimension", (byte)dimension, isAligned: false));
        }

        public static TestObject GameObject(long pathId, string name, bool isActive, IReadOnlyList<long> componentPathIds)
        {
            IEnumerable<TestField> componentQuery =
                from componentPathId in componentPathIds
                select Component(componentPathId);

            List<TestField> components = componentQuery.ToList();

            return new TestObject(GameObjectClassId, pathId, TestField.Factory.Structure(
                "GameObject",
                "Base",
                TestField.Factory.Vector("vector", "m_Component", Component(0), components),
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Bool("m_IsActive", isActive)));

            static TestField Component(long componentPathId) =>
                TestField.Factory.Structure("ComponentPair", "data", TestField.Factory.Pointer("component", 0, componentPathId));
        }

        /// <summary>
        /// A RectTransform, laid out as Unity's UI lays it out: its anchors in its parent's rect, its pivot, its position from the anchors and its size beyond them, and
        ///  its scale.
        /// </summary>
        public static TestObject RectTransform(long pathId, long gameObjectPathId, long fatherPathId, IReadOnlyList<long> childPathIds, TestRect rect)
        {
            IEnumerable<TestField> childQuery =
                from childPathId in childPathIds
                select TestField.Factory.Pointer("data", 0, childPathId);

            List<TestField> children = childQuery.ToList();

            return new TestObject(RectTransformClassId, pathId, TestField.Factory.Structure(
                "RectTransform",
                "Base",
                TestField.Factory.Pointer("m_GameObject", 0, gameObjectPathId),
                TestField.Factory.Quaternion("m_LocalRotation", rect.Rotation.X, rect.Rotation.Y, rect.Rotation.Z, rect.Rotation.W),
                TestField.Factory.Vector3("m_LocalScale", rect.Scale, rect.Scale, 1),
                TestField.Factory.Vector("vector", "m_Children", TestField.Factory.Pointer("data", 0, 0), children),
                TestField.Factory.Pointer("m_Father", 0, fatherPathId),
                TestField.Factory.Vector2("m_AnchorMin", rect.AnchorMinX, rect.AnchorMinY),
                TestField.Factory.Vector2("m_AnchorMax", rect.AnchorMaxX, rect.AnchorMaxY),
                TestField.Factory.Vector2("m_AnchoredPosition", rect.X, rect.Y),
                TestField.Factory.Vector2("m_SizeDelta", rect.Width, rect.Height),
                TestField.Factory.Vector2("m_Pivot", rect.PivotX, rect.PivotY)));
        }

        /// <summary>
        /// The game's Image component: its sprite and mesh (in the external file <paramref name="fileId"/>, 0 for none), the sprite's raw size the mesh is in, and its colour.
        /// </summary>
        public static TestObject Image(long pathId, long gameObjectPathId, bool isEnabled, int fileId, long spritePathId, long meshPathId, float rawWidth, float rawHeight, float alpha = 1) =>
            new TestObject(MonoBehaviourClassId, pathId, TestField.Factory.Structure(
                "MonoBehaviour",
                "Base",
                TestField.Factory.Pointer("m_GameObject", 0, gameObjectPathId),
                TestField.Factory.Byte("m_Enabled", isEnabled ? (byte)1 : (byte)0),
                TestField.Factory.Color("m_Color", 1, 1, 1, alpha),
                TestField.Factory.Pointer("m_Sprite", fileId, spritePathId),
                TestField.Factory.Vector2("mRawSpriteSize", rawWidth, rawHeight),
                TestField.Factory.Pointer("mMesh", meshPathId == 0 ? 0 : fileId, meshPathId)));

        /// <summary>
        /// A CanvasGroup, whose <paramref name="alpha"/> multiplies the alpha of everything under its GameObject.
        /// </summary>
        public static TestObject CanvasGroup(long pathId, long gameObjectPathId, float alpha) =>
            new TestObject(CanvasGroupClassId, pathId, TestField.Factory.Structure(
                "CanvasGroup",
                "Base",
                TestField.Factory.Pointer("m_GameObject", 0, gameObjectPathId),
                TestField.Factory.Float("m_Alpha", alpha)));

        /// <summary>
        /// A legacy Animation component and the clips it plays.
        /// </summary>
        public static TestObject Animation(long pathId, long gameObjectPathId, IReadOnlyList<long> clipPathIds)
        {
            IEnumerable<TestField> clipQuery =
                from clipPathId in clipPathIds
                select TestField.Factory.Pointer("data", 0, clipPathId);

            List<TestField> clips = clipQuery.ToList();

            return new TestObject(AnimationClassId, pathId, TestField.Factory.Structure(
                "Animation",
                "Base",
                TestField.Factory.Pointer("m_GameObject", 0, gameObjectPathId),
                TestField.Factory.Byte("m_Enabled", 1),
                TestField.Factory.Vector("vector", "m_Animations", TestField.Factory.Pointer("data", 0, 0), clips)));
        }

        /// <summary>
        /// An animation clip with float curves, each a property (<paramref name="floatCurves"/>' attribute, such as m_Alpha) of the object at a path below the animated
        ///  GameObject, with its keys (time and value).
        /// </summary>
        public static TestObject AnimationClip(long pathId, string name, IReadOnlyList<(string Path, string Attribute, IReadOnlyList<(float Time, float Value)> Keys)> floatCurves)
        {
            IEnumerable<TestField> curveQuery =
                from floatCurve in floatCurves
                select FloatCurve(floatCurve.Path, floatCurve.Attribute, floatCurve.Keys);

            List<TestField> curves = curveQuery.ToList();

            return new TestObject(AnimationClipClassId, pathId, TestField.Factory.Structure(
                "AnimationClip",
                "Base",
                TestField.Factory.Text("m_Name", name),
                TestField.Factory.Vector("vector", "m_FloatCurves", FloatCurve("", "", []), curves)));

            static TestField FloatCurve(string path, string attribute, IReadOnlyList<(float Time, float Value)> keys)
            {
                IEnumerable<TestField> keyQuery =
                    from key in keys
                    select Keyframe(key.Time, key.Value);

                List<TestField> keyframes = keyQuery.ToList();

                return TestField.Factory.Structure(
                    "FloatCurve",
                    "data",
                    TestField.Factory.Structure("AnimationCurve", "curve", TestField.Factory.Vector("vector", "m_Curve", Keyframe(0, 0), keyframes)),
                    TestField.Factory.Text("attribute", attribute),
                    TestField.Factory.Text("path", path));
            }

            static TestField Keyframe(float time, float value) =>
                TestField.Factory.Structure("Keyframe", "data", TestField.Factory.Float("time", time), TestField.Factory.Float("value", value));
        }
    }
}
