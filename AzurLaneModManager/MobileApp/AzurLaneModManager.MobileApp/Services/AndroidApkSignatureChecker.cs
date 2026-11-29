using Android.Content;
using Android.Content.PM;
using AzurLaneModManager.MobileApp.Updating;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Compares an APK's signing certificates with this app's through Android's package manager.
/// </summary>
public sealed class AndroidApkSignatureChecker : IApkSignatureChecker
{
    /// <inheritdoc/>
    public bool IsSignedLikeThisApp(string apkPath)
    {
        Context context = Android.App.Application.Context;
        PackageManager packageManager = context.PackageManager!;
        SigningInfo? ownSigning = packageManager.GetPackageInfo(context.PackageName!, PackageInfoFlags.SigningCertificates)?.SigningInfo;

        // The overload that replaces this one needs Android 13, and the app also runs on Android 12L.
#pragma warning disable CA1422
        SigningInfo? apkSigning = packageManager.GetPackageArchiveInfo(apkPath, PackageInfoFlags.SigningCertificates)?.SigningInfo;
#pragma warning restore CA1422
        if (ownSigning is null || apkSigning is null)
            return false;

        HashSet<string> apkCertificates = ReadCertificates(apkSigning);
        List<Signature> ownSigners = ownSigning.GetApkContentsSigners()?.ToList() ?? [];

        return ownSigners.Count > 0 && ownSigners.All(signer => apkCertificates.Contains(signer.ToCharsString()!));
    }

    // A key that was rotated lists the keys before it, which an update signed with the newer key may install over.
    private static HashSet<string> ReadCertificates(SigningInfo signing)
    {
        Signature[]? signatures = signing.HasMultipleSigners ? signing.GetApkContentsSigners() : signing.GetSigningCertificateHistory();
        HashSet<string> certificates = [];
        foreach (Signature signature in signatures ?? [])
            certificates.Add(signature.ToCharsString()!);

        return certificates;
    }
}
