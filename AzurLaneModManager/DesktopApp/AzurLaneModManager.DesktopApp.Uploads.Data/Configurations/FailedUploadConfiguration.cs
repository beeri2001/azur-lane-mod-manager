using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;

/// <summary>
/// How a <see cref="FailedUpload"/> is stored: the review and why it failed, pointing at its proposal
/// (<see cref="ProposedModConfiguration"/>), which goes with it. The model has no setters, so each property is named here
/// and EF Core fills its backing field.
/// </summary>
internal sealed class FailedUploadConfiguration : IEntityTypeConfiguration<FailedUpload>
{
    /// <summary>
    /// The foreign key to the proposal; the model has only the navigation.
    /// </summary>
    internal const string ProposedModIdProperty = "ProposedModId";

    public void Configure(EntityTypeBuilder<FailedUpload> failedUpload)
    {
        failedUpload.HasKey(entity => entity.Id);
        failedUpload.Property(entity => entity.Id)
            .ValueGeneratedNever();

        failedUpload.Property(entity => entity.IsChecked);
        failedUpload.Property(entity => entity.ChosenGameDirectory);
        failedUpload.Property(entity => entity.Outcome);
        failedUpload.Property(entity => entity.LeftDraftId);
        failedUpload.Property(entity => entity.FailedAtUtc);

        failedUpload.HasOne(entity => entity.ProposedMod)
            .WithOne()
            .HasForeignKey<FailedUpload>(ProposedModIdProperty)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        failedUpload.HasIndex(entity => entity.FailedAtUtc);
    }
}
