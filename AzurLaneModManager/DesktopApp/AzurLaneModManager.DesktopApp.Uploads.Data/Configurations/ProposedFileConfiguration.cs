using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;

/// <summary>
/// How a <see cref="ProposedFile"/> of a kept proposal is stored: its own row, pointing at its proposal, with its place
/// among the proposal's files. A file is created with its own constructor, which works out its target path again.
/// </summary>
internal sealed class ProposedFileConfiguration : IEntityTypeConfiguration<ProposedFile>
{
    /// <summary>
    /// The foreign key to the proposal; the model has none.
    /// </summary>
    internal const string ProposedModIdProperty = "ProposedModId";

    /// <summary>
    /// The file's place among its proposal's files (0, 1, ...): they are read back in the planner's order.
    /// </summary>
    internal const string PositionProperty = "Position";

    public void Configure(EntityTypeBuilder<ProposedFile> proposedFile)
    {
        proposedFile.HasKey(entity => entity.Id);
        proposedFile.Property(entity => entity.Id)
            .ValueGeneratedNever();

        proposedFile.Property(entity => entity.SourcePath);
        proposedFile.Property(entity => entity.FileName);
        proposedFile.Property(entity => entity.GameDirectory);
        proposedFile.Property(entity => entity.IsChangedSinceExport);
        proposedFile.Property(entity => entity.IsNamedOtherwise);
        proposedFile.Ignore(entity => entity.IsOfOtherSkin);
        proposedFile.Ignore(entity => entity.TargetPath);
        proposedFile.Property<int>(PositionProperty);
    }
}
