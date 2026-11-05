namespace AzurLaneModManager.Bundles.Pictures;

/// <summary>
/// A picture read from, or put together from, the game's bundles: its size and its pixels, RGBA (one byte each,
/// straight alpha), top row first.
/// </summary>
public sealed class UnityPicture
{
    public int Width { get; }

    public int Height { get; }

    public byte[] Pixels { get; }

    public UnityPicture(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }
}
