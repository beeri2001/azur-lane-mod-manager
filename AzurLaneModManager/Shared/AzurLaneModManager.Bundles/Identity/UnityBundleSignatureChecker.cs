namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// Tells whether a file is a Unity asset bundle, which every game file is, by the bytes such a bundle starts with
/// ("UnityFS"). Only those first bytes are read, not what is in the bundle.
/// </summary>
public sealed class UnityBundleSignatureChecker
{
    private static readonly byte[] Signature = "UnityFS"u8.ToArray();

    /// <summary>
    /// Whether the file at <paramref name="path"/> starts with the signature; a file shorter than it does not. A file
    /// that cannot be opened (gone, in use, not allowed, or a path that names no file) is
    /// <see cref="UnityBundleCheck.Unreadable"/>.
    /// </summary>
    public UnityBundleCheck Check(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            Span<byte> start = stackalloc byte[Signature.Length];
            int readCount = stream.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);

            return readCount == Signature.Length && start.SequenceEqual(Signature) ? UnityBundleCheck.Bundle : UnityBundleCheck.NotBundle;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return UnityBundleCheck.Unreadable;
        }
    }
}
