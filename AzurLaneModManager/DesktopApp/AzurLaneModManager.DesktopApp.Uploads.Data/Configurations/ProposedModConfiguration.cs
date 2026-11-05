using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;

/// <summary>
/// How a <see cref="ProposedMod"/> of a failed upload is stored: its own row, with the draft and its edits as columns of
/// that row (the draft's lists, the manual review reasons and the missing, left-out and unused files' paths as JSON), and its files (<see cref="ProposedFileConfiguration"/>),
/// which go with it. The model has no setters, so each property is named here and EF Core fills its backing field.
/// </summary>
internal sealed class ProposedModConfiguration : IEntityTypeConfiguration<ProposedMod>
{
    public void Configure(EntityTypeBuilder<ProposedMod> proposedMod)
    {
        proposedMod.HasKey(entity => entity.Id);
        proposedMod.Property(entity => entity.Id)
            .ValueGeneratedNever();

        proposedMod.Property(entity => entity.PreviewImagePath);
        proposedMod.Property(entity => entity.IsPreviewCreated);
        proposedMod.Property(entity => entity.SourcePath);
        proposedMod.Property(entity => entity.Layout);
        // A kept upload is reviewed again as it was, and not read from its directory again.
        proposedMod.Ignore(entity => entity.ReimportDirectoryPath);
        proposedMod.PrimitiveCollection(entity => entity.ManualReviewReasons);
        proposedMod.PrimitiveCollection(entity => entity.MissingFilePaths);
        proposedMod.PrimitiveCollection(entity => entity.LeftOutFilePaths);
        proposedMod.PrimitiveCollection(entity => entity.UnusedFilePaths);
        proposedMod.PrimitiveCollection(entity => entity.UnusedFileSourcePaths);

        // The draft has no identity of its own: it is part of the proposal, in the same row, and so is its preview's
        // placement.
        proposedMod.OwnsOne(entity => entity.ModDraft, draft =>
        {
            draft.OwnsOne(entity => entity.PreviewPlacement);
            draft.Navigation(entity => entity.PreviewPlacement)
                .IsRequired();
        });
        proposedMod.Navigation(entity => entity.ModDraft)
            .IsRequired();

        proposedMod.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(ProposedFileConfiguration.ProposedModIdProperty)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
