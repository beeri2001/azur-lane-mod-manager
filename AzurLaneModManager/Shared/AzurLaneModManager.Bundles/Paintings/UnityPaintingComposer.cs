using AzurLaneModManager.Bundles.Pictures;

namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// Puts a painting's layers together into one picture, as the game shows it: each layer's texture through its mesh
/// (sampled between pixels), stretched from its raw size into its rect, over the layers before it. The picture is as
/// large as the textures allow (user, 2026-10-22): the painting is drawn at the scale at which its most detailed layer
/// keeps one texture pixel per pixel, counting the texture pixels its mesh shows over the part of its rect the mesh
/// covers (a layer's raw size can be much larger than its texture), but never larger than the painting's own layout (one
/// pixel per unit), as the game shows it. The empty margins around what is drawn are left out.
/// </summary>
public sealed class UnityPaintingComposer
{
    // Leaves out a sliver that float rounding adds to a size (100 times 0.02f is a little over 2).
    private const float SizeTolerance = 0.001f;

    // How far outside a triangle a pixel's centre may lie and still count, against float rounding along its edges.
    private const float EdgeTolerance = 0.0001f;

    /// <exception cref="ArgumentException"><paramref name="painting"/> has no layers.</exception>
    public UnityPicture Compose(UnityPainting painting)
    {
        if (painting.Layers.Count == 0)
            throw new ArgumentException("A painting without layers has no picture.", nameof(painting));

        float scale = ChooseScale(painting.Layers);

        Canvas canvas = new Canvas(
            Math.Max(1, (int)MathF.Ceiling(painting.Width * scale - SizeTolerance)),
            Math.Max(1, (int)MathF.Ceiling(painting.Height * scale - SizeTolerance)));

        for (int index = 0; index < painting.Layers.Count; index++)
            DrawLayer(canvas, painting, painting.Layers[index], scale, index + 1);

        return canvas.Trim();
    }

    // The most detailed layer decides, up to one pixel per painting unit: the game shows a piece packed more finely than
    // its rect (a small background detail) no larger than its rect either.
    private static float ChooseScale(IReadOnlyList<UnityPaintingLayer> layers)
    {
        float scale = layers.Max(Density);
        return scale > 0 ? Math.Min(scale, 1) : 1;
    }

    // Texture pixels per painting unit along a side: the texture area the mesh's triangles show over the rect area they
    // cover; 0 for a layer that covers nothing.
    private static float Density(UnityPaintingLayer layer)
    {
        if (layer.RawWidth <= 0 || layer.RawHeight <= 0)
            return 0;

        float rectUnitsPerRawX = layer.Width / layer.RawWidth;
        float rectUnitsPerRawY = layer.Height / layer.RawHeight;
        double texturePixels = 0;
        double rectArea = 0;
        for (int triangle = 0; triangle + 2 < layer.Indices.Count; triangle += 3)
        {
            UnityMeshVertex a = layer.Vertices[layer.Indices[triangle]];
            UnityMeshVertex b = layer.Vertices[layer.Indices[triangle + 1]];
            UnityMeshVertex c = layer.Vertices[layer.Indices[triangle + 2]];
            texturePixels += Math.Abs((b.U - a.U) * (c.V - a.V) - (c.U - a.U) * (b.V - a.V)) / 2 * layer.Texture.Width * layer.Texture.Height;
            rectArea += Math.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)) / 2 * rectUnitsPerRawX * rectUnitsPerRawY;
        }

        return rectArea <= 0 ? 0 : (float)Math.Sqrt(texturePixels / rectArea);
    }

    // Each triangle onto the canvas: its corners from the layer's raw size into the layer's rect, then into the picture's
    // pixels (top row first). A pixel is drawn once per layer, also where two triangles share an edge.
    private static void DrawLayer(Canvas canvas, UnityPainting painting, UnityPaintingLayer layer, float scale, int layerNumber)
    {
        float ToCanvasX(float x) =>
            (layer.Left + x / layer.RawWidth * layer.Width) * scale;

        float ToCanvasY(float y) =>
            (painting.Height - (layer.Bottom + y / layer.RawHeight * layer.Height)) * scale;

        for (int triangle = 0; triangle + 2 < layer.Indices.Count; triangle += 3)
        {
            UnityMeshVertex first = layer.Vertices[layer.Indices[triangle]];
            UnityMeshVertex second = layer.Vertices[layer.Indices[triangle + 1]];
            UnityMeshVertex third = layer.Vertices[layer.Indices[triangle + 2]];
            CanvasVertex a = new CanvasVertex(ToCanvasX(first.X), ToCanvasY(first.Y), first.U, first.V);
            CanvasVertex b = new CanvasVertex(ToCanvasX(second.X), ToCanvasY(second.Y), second.U, second.V);
            CanvasVertex c = new CanvasVertex(ToCanvasX(third.X), ToCanvasY(third.Y), third.U, third.V);
            DrawTriangle(canvas, layer, a, b, c, layerNumber);
        }
    }

    private static void DrawTriangle(Canvas canvas, UnityPaintingLayer layer, CanvasVertex a, CanvasVertex b, CanvasVertex c, int layerNumber)
    {
        float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
        if (MathF.Abs(area) < 1e-6f)
            return;

        int left = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X))));
        int right = Math.Min(canvas.Width - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
        int top = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))));
        int bottom = Math.Min(canvas.Height - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));

        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                float centreX = x + 0.5f;
                float centreY = y + 0.5f;
                float weightA = ((b.X - centreX) * (c.Y - centreY) - (c.X - centreX) * (b.Y - centreY)) / area;
                float weightB = ((c.X - centreX) * (a.Y - centreY) - (a.X - centreX) * (c.Y - centreY)) / area;
                float weightC = 1 - weightA - weightB;
                if (weightA < -EdgeTolerance || weightB < -EdgeTolerance || weightC < -EdgeTolerance)
                    continue;

                if (!canvas.TryMark(x, y, layerNumber))
                    continue;

                float u = weightA * a.U + weightB * b.U + weightC * c.U;
                float v = weightA * a.V + weightB * b.V + weightC * c.V;
                canvas.Blend(x, y, SampleTexture(layer.Texture, u, v), layer.Tint);
            }
        }
    }

    // Between the four nearest pixels, weighted by their alpha, so a transparent neighbour does not darken the edge. The
    // UVs count from the texture's bottom; the picture's rows from its top.
    private static TextureSample SampleTexture(UnityPicture texture, float u, float v)
    {
        float sampleX = u * texture.Width - 0.5f;
        float sampleY = (1 - v) * texture.Height - 0.5f;
        int baseX = (int)MathF.Floor(sampleX);
        int baseY = (int)MathF.Floor(sampleY);
        float fractionX = sampleX - baseX;
        float fractionY = sampleY - baseY;

        float red = 0;
        float green = 0;
        float blue = 0;
        float alpha = 0;
        for (int corner = 0; corner < 4; corner++)
        {
            int cornerX = Math.Clamp(baseX + (corner & 1), 0, texture.Width - 1);
            int cornerY = Math.Clamp(baseY + (corner >> 1), 0, texture.Height - 1);
            float weight = ((corner & 1) == 1 ? fractionX : 1 - fractionX) * ((corner >> 1) == 1 ? fractionY : 1 - fractionY);
            int at = (cornerY * texture.Width + cornerX) * 4;
            float cornerAlpha = texture.Pixels[at + 3] / 255f * weight;
            red += texture.Pixels[at] / 255f * cornerAlpha;
            green += texture.Pixels[at + 1] / 255f * cornerAlpha;
            blue += texture.Pixels[at + 2] / 255f * cornerAlpha;
            alpha += cornerAlpha;
        }

        return alpha <= 0 ? new TextureSample(0, 0, 0, 0) : new TextureSample(red / alpha, green / alpha, blue / alpha, alpha);
    }

    /// <summary>
    /// A triangle's corner on the canvas, in pixels from its top-left corner, with its texture point.
    /// </summary>
    private sealed class CanvasVertex
    {
        internal float X { get; }

        internal float Y { get; }

        internal float U { get; }

        internal float V { get; }

        internal CanvasVertex(float x, float y, float u, float v)
        {
            X = x;
            Y = y;
            U = u;
            V = v;
        }
    }

    /// <summary>
    /// A colour sampled from a texture, each part from 0 to 1, straight alpha.
    /// </summary>
    private sealed class TextureSample
    {
        internal float Red { get; }

        internal float Green { get; }

        internal float Blue { get; }

        internal float Alpha { get; }

        internal TextureSample(float red, float green, float blue, float alpha)
        {
            Red = red;
            Green = green;
            Blue = blue;
            Alpha = alpha;
        }
    }

    /// <summary>
    /// The picture being drawn: RGBA bytes (straight alpha), top row first, and which layer last drew each pixel.
    /// </summary>
    private sealed class Canvas
    {
        private readonly byte[] _pixels;
        private readonly int[] _drawnBy;

        internal int Width { get; }

        internal int Height { get; }

        internal Canvas(int width, int height)
        {
            Width = width;
            Height = height;

            _pixels = new byte[width * height * 4];
            _drawnBy = new int[width * height];
        }

        /// <summary>
        /// Whether the layer has not drawn the pixel yet; marks it as drawn by it.
        /// </summary>
        internal bool TryMark(int x, int y, int layerNumber)
        {
            int at = y * Width + x;
            if (_drawnBy[at] == layerNumber)
                return false;

            _drawnBy[at] = layerNumber;
            return true;
        }

        // The sample, tinted, over what is there.
        internal void Blend(int x, int y, TextureSample sample, UnityColor tint)
        {
            float sourceAlpha = sample.Alpha * tint.Alpha;
            if (sourceAlpha <= 0)
                return;

            int at = (y * Width + x) * 4;
            float targetAlpha = _pixels[at + 3] / 255f;
            float outAlpha = sourceAlpha + targetAlpha * (1 - sourceAlpha);
            _pixels[at] = BlendChannel(sample.Red * tint.Red, _pixels[at], sourceAlpha, targetAlpha, outAlpha);
            _pixels[at + 1] = BlendChannel(sample.Green * tint.Green, _pixels[at + 1], sourceAlpha, targetAlpha, outAlpha);
            _pixels[at + 2] = BlendChannel(sample.Blue * tint.Blue, _pixels[at + 2], sourceAlpha, targetAlpha, outAlpha);
            _pixels[at + 3] = ToByte(outAlpha);
        }

        /// <summary>
        /// The picture without the fully transparent rows and columns around what is drawn; the whole canvas when
        /// nothing is.
        /// </summary>
        internal UnityPicture Trim()
        {
            int left = Width;
            int right = -1;
            int top = Height;
            int bottom = -1;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_pixels[(y * Width + x) * 4 + 3] == 0)
                        continue;

                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }

            if (right < 0)
                return new UnityPicture(Width, Height, _pixels);

            int width = right - left + 1;
            int height = bottom - top + 1;
            byte[] pixels = new byte[width * height * 4];
            for (int row = 0; row < height; row++)
                Array.Copy(_pixels, ((top + row) * Width + left) * 4, pixels, row * width * 4, width * 4);

            return new UnityPicture(width, height, pixels);
        }

        private static byte BlendChannel(float source, byte target, float sourceAlpha, float targetAlpha, float outAlpha) =>
            ToByte((source * sourceAlpha + target / 255f * targetAlpha * (1 - sourceAlpha)) / outAlpha);

        private static byte ToByte(float value) =>
            (byte)Math.Clamp((int)MathF.Round(value * 255f), 0, 255);
    }
}
