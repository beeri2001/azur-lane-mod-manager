using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;

namespace AzurLaneModManager.Tests.ModInstall;

public sealed class ModInstallExceptionMessagesTests
{
    private const string FallbackText = "Something went wrong. Try again.";

    [Fact]
    public void EveryExceptionTheInstallerThrowsHasItsOwnText()
    {
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Amagi" };
        Mod other = new Mod { Id = Guid.NewGuid(), Name = "Kaga" };
        Exception[] exceptions =
        [
            new RequiresAzurLaneInstalledException(),
            new RequiresAzurLaneClosedException(),
            new ModConflictException(mod, [other]),
            new ModBusyException(mod),
            new ModNotFullySyncedException(mod),
            new ModInstallFailedException(mod),
            new ModUninstallFailedException(mod)
        ];

        List<string> texts = exceptions.Select(ModInstallExceptionMessages.Map.Describe).ToList();

        Assert.DoesNotContain(FallbackText, texts);
        Assert.Equal(exceptions.Length, texts.Distinct().Count());
    }

    [Fact]
    public void AConflictNamesTheModsInTheWay()
    {
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Amagi" };
        Mod[] conflicts = [new Mod { Id = Guid.NewGuid(), Name = "Kaga" }, new Mod { Id = Guid.NewGuid(), Name = "Akagi" }];

        string text = ModInstallExceptionMessages.Map.Describe(new ModConflictException(mod, conflicts));

        Assert.Contains("'Amagi'", text);
        Assert.Contains("'Kaga', 'Akagi'", text);
    }

    [Fact]
    public void AnythingElseGetsTheGeneralText() =>
        Assert.Equal(FallbackText, ModInstallExceptionMessages.Map.Describe(new IOException("disk full")));
}
