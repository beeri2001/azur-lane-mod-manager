namespace AzurLaneModManager.Importing.Models.Scanning;

/// <summary>
/// What a file is, judged by its name and size only.
/// </summary>
internal enum FileKind
{
    #region Part of a mod

    /// <summary>
    /// A game bundle: a file without an extension that is not empty.
    /// </summary>
    Bundle = 10,

    #endregion

    #region Not part of a mod

    /// <summary>
    /// An image, one of:
    /// <list type="bullet">
    /// <item><see cref="ImportingConstants.FileExtensions.Png"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Jpg"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Jpeg"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Webp"/></item>
    /// </list>
    /// </summary>
    Image = 20,

    /// <summary>
    /// A note, one of:
    /// <list type="bullet">
    /// <item><see cref="ImportingConstants.FileExtensions.Text"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Ini"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Markdown"/></item>
    /// </list>
    /// </summary>
    Note = 21,

    /// <summary>
    /// An archive, one of:
    /// <list type="bullet">
    /// <item><see cref="ImportingConstants.FileExtensions.Rar"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.SevenZip"/></item>
    /// <item><see cref="ImportingConstants.FileExtensions.Zip"/></item>
    /// </list>
    /// </summary>
    Archive = 22,

    /// <summary>
    /// Anything else, including an empty file without an extension.
    /// </summary>
    Other = 23

    #endregion
}
