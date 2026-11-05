namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// The outcome of reading one file's <see cref="UnityBundleIdentity"/>.
/// </summary>
public sealed class UnityBundleReading
{
    public UnityBundleRead Result { get; }

    /// <summary>
    /// What the bundle says about itself; null unless <see cref="Result"/> is <see cref="UnityBundleRead.Read"/>.
    /// </summary>
    public UnityBundleIdentity? Identity { get; }

    private UnityBundleReading(UnityBundleRead result, UnityBundleIdentity? identity)
    {
        Result = result;
        Identity = identity;
    }

    public static class Factory
    {
        public static UnityBundleReading Read(UnityBundleIdentity identity) =>
            new UnityBundleReading(UnityBundleRead.Read, identity);

        public static UnityBundleReading NotRead(UnityBundleRead result) =>
            new UnityBundleReading(result, null);
    }
}
