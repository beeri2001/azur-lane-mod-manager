using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The names both apps show for a mod's category ("Skin") and for how a skin or a character painting is animated ("Live2D"), never the stored codes.
/// A value the app does not know is shown as it is stored.
/// </summary>
public sealed class ModCategoryNamer
{
    private static readonly IReadOnlyDictionary<string, string> CategoryTexts = new Dictionary<string, string>
    {
        [ModConstants.Categories.Skin] = DisplayableText.Import.Skin,
        [ModConstants.Categories.LoadingScreen] = DisplayableText.Import.LoadingScreen,
        [ModConstants.Categories.LoginScreen] = DisplayableText.Import.LoginScreen,
        [ModConstants.Categories.FactionLoadingScreen] = DisplayableText.Import.FactionLoadingScreen,
        [ModConstants.Categories.CharacterPainting] = DisplayableText.Import.CharacterPainting
    };

    private static readonly IReadOnlyDictionary<string, string> SubCategoryTexts = new Dictionary<string, string>
    {
        [ModConstants.SkinSubCategories.Static] = DisplayableText.Import.Static,
        [ModConstants.SkinSubCategories.Dynamic] = DisplayableText.Import.Dynamic,
        [ModConstants.SkinSubCategories.Live2D] = DisplayableText.Import.Live2D
    };

    public string NameCategory(string category) =>
        CategoryTexts.GetValueOrDefault(category, category);

    /// <summary>
    /// The name of <paramref name="subCategory"/>, or an empty text when the mod has none.
    /// </summary>
    public string NameSubCategory(string? subCategory) =>
        subCategory is null ? string.Empty : SubCategoryTexts.GetValueOrDefault(subCategory, subCategory);

    /// <summary>
    /// The mod's kind as one text: "Skin, Live2D", or "Loading screen" when it has no subcategory.
    /// </summary>
    public string NameKind(string category, string? subCategory) =>
        string.IsNullOrEmpty(subCategory) ? NameCategory(category) : DisplayableText.ModDetails.Kind(NameCategory(category), NameSubCategory(subCategory));
}
