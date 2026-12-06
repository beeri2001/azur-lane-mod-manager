namespace AzurLaneModManager.AzurLaneFiles.Files;

/// <summary>
/// How <see cref="IAzurLaneFileReader.HashFilesAsync"/> hashes the files.
/// </summary>
public enum AzurLaneFileHashAlgorithm
{
    #region Algorithms

    /// <summary>
    /// SHA-256, the hash a mod's files are known by.
    /// </summary>
    Sha256 = 10,

    /// <summary>
    /// MD5, the hash the game's own hash lists use.
    /// </summary>
    Md5 = 11

    #endregion
}
