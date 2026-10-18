using AzurLaneModManager.DesktopApp.Uploads;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;

/// <summary>
/// How a <see cref="FailedUpload"/> is stored: the review and why it failed, in a row that goes by its proposal's id
/// (<see cref="ProposedModConfiguration"/>) and goes with the proposal. The model has no setters, so each property is
/// named here and EF Core fills its backing field.
/// </summary>
internal sealed class FailedUploadConfiguration : IEntityTypeConfiguration<FailedUpload>
{
    /// <summary>
    /// The key, which is also the foreign key to the proposal: a proposal has one failed upload at most. The model has only
    /// the navigation.
    /// </summary>
    internal const string ProposedModIdProperty = "ProposedModId";

    public void Configure(EntityTypeBuilder<FailedUpload> failedUpload)
    {
        failedUpload.Property<Guid>(ProposedModIdProperty)
            .ValueGeneratedNever();
        failedUpload.HasKey(ProposedModIdProperty);

        failedUpload.Property(entity => entity.IsChecked);
        failedUpload.Property(entity => entity.ChosenGameDirectory);
        failedUpload.Property(entity => entity.Outcome);
        failedUpload.Property(entity => entity.LeftDraftId);
        failedUpload.Property(entity => entity.LeftDraftServer);
        failedUpload.Property(entity => entity.FailedAtUtc);

        failedUpload.HasOne(entity => entity.ProposedMod)
            .WithOne()
            .HasForeignKey<FailedUpload>(ProposedModIdProperty)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        failedUpload.HasIndex(entity => entity.FailedAtUtc);
    }
}
