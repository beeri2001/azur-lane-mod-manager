using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Tests.Support.Bundles;
using StbImageSharp;

namespace AzurLaneModManager.Bundles.Tests;

public sealed class PngWriterTests
{
    [Fact]
    public void WritesAPngWithThePicturesPixels()
    {
        TestPicture expected = TestPicture.Factory.TopAndBottom(3, 4, (0, 255, 0, 255), (0, 0, 255, 128));
        using MemoryStream stream = new MemoryStream();

        new PngWriter().Write(new UnityPicture(expected.Width, expected.Height, expected.Pixels), stream);

        stream.Position = 0;
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        Assert.Equal((3, 4), (image.Width, image.Height));
        Assert.Equal(expected.Pixels, image.Data);
    }
}
