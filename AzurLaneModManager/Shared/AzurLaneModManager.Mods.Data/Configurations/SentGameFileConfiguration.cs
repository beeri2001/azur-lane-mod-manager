using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="SentGameFile"/> is stored: one per game path.
/// </summary>
internal sealed class SentGameFileConfiguration : IEntityTypeConfiguration<SentGameFile>
{
    public void Configure(EntityTypeBuilder<SentGameFile> sentFile) =>
        sentFile.HasKey(file => file.TargetPath);
}
