namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// Where a reviewed mod stands (<see cref="ReviewedMod"/>), from its problems (<see cref="ModReviewProblem"/>).
/// </summary>
public enum ModReviewState
{
    #region Uploaded

    /// <summary>
    /// Imported and without problems: it is uploaded.
    /// </summary>
    Ready = 10,

    #endregion

    #region Not uploaded yet

    /// <summary>
    /// Its only problem is that the user has not checked it yet (<see cref="ModReviewProblem.NotChecked"/>).
    /// </summary>
    ToCheck = 20,

    /// <summary>
    /// It breaks a rule that has to be fixed first: its name, its kind or its files.
    /// </summary>
    Invalid = 21,

    #endregion

    #region Left out

    /// <summary>
    /// The user chose not to import it.
    /// </summary>
    Excluded = 30

    #endregion
}
