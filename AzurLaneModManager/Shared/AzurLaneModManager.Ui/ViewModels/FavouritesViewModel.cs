using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// The favourites on every page of an app that shows a mod: the heart's command, the texts with the group's own name, and the notice a change may need.
/// The pages share this one, so a notice stays when the user goes from one to the other.
/// The cards' hearts (<see cref="ModCard.IsFavourite"/>) belong to the library, which follows <see cref="ModGroupsChanged"/>.
/// </summary>
public sealed class FavouritesViewModel : ViewModelBase
{
    private readonly ModGroupService _modGroupService;
    // One command per mod: a second tap on the same heart waits for the first, but other hearts stay usable meanwhile.
    private readonly Dictionary<Guid, AsyncRelayCommand> _toggleCommandsByModId = [];
    private FavouritesNotice? _notice;

    /// <summary>
    /// Whether the app knows the favourites; until it read them once, no heart shows.
    /// </summary>
    public bool IsAvailable => _modGroupService.Favourites is not null;

    /// <summary>
    /// The group's name, as the mod server has it; empty until it was read.
    /// </summary>
    public string GroupName => _modGroupService.Favourites?.Name ?? string.Empty;

    public string AddText => DisplayableText.ModGroups.Add(GroupName);

    public string RemoveText => DisplayableText.ModGroups.Remove(GroupName);

    /// <summary>
    /// What the last change has to say, or null when there is nothing (more) to say.
    /// </summary>
    public FavouritesNotice? Notice
    {
        get => _notice;
        private set => SetProperty(ref _notice, value);
    }

    /// <summary>
    /// Make the <see cref="ModCard"/> it is given a favourite, or no favourite any more when it is one.
    /// </summary>
    public ICommand ToggleCommand { get; }

    public ICommand CloseNoticeCommand { get; }

    public FavouritesViewModel(ModGroupService modGroupService, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modGroupService = modGroupService;

        ToggleCommand = CreateCommand<ModCard>(DisplayableText.Actions.ModGroups.Toggle, Toggle);
        CloseNoticeCommand = CreateCommand(DisplayableText.Actions.ModGroups.CloseNotice, CloseNotice);

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<ModGroupsChanged>(OnModGroupsChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Add the mods to the favourites.
    /// When others there change the same game files, nothing changes until the user agrees to lose those.
    /// </summary>
    public Task AddAsync(IReadOnlyList<Mod> mods) =>
        AddAsync(mods, []);

    /// <summary>
    /// Take the mods out of the favourites.
    /// </summary>
    public async Task RemoveAsync(IReadOnlyList<Mod> mods)
    {
        ModGroup? group = _modGroupService.Favourites;
        if (group is null)
            return;

        CloseNotice();
        ModGroupChangeResult result = await Task.Run(() => _modGroupService.RemoveModsAsync(group.Id, GetIds(mods)));
        if (result.Outcome != ModGroupChangeOutcome.Done)
            Notice = DescribeFailure(result.Outcome, group.Name, mods);
    }

    public void CloseNotice() =>
        Notice = null;

    private void Toggle(ModCard card)
    {
        if (!_toggleCommandsByModId.TryGetValue(card.Id, out AsyncRelayCommand? command))
        {
            command = CreateAsyncCommand<ModCard>(DisplayableText.Actions.ModGroups.Toggle, ToggleAsync);
            _toggleCommandsByModId.Add(card.Id, command);
        }

        command.Execute(card);
    }

    private Task ToggleAsync(ModCard card) =>
        _modGroupService.IsFavourite(card.Id) ? RemoveAsync(new List<Mod> { card.Mod }) : AddAsync(new List<Mod> { card.Mod });

    // With the mods the user agreed to lose for it.
    private async Task AddAsync(IReadOnlyList<Mod> mods, IReadOnlyList<Mod> replacedMods)
    {
        ModGroup? group = _modGroupService.Favourites;
        if (group is null)
            return;

        CloseNotice();
        ModGroupChangeResult result = await Task.Run(() => _modGroupService.AddModsAsync(group.Id, GetIds(mods), GetIds(replacedMods)));
        // The notice of another heart's change, made meanwhile, stays.
        if (result.Outcome == ModGroupChangeOutcome.Done)
            return;

        Notice = result.Outcome switch
        {
            ModGroupChangeOutcome.Overlaps when result.ClashingMods.Count > 0 => new FavouritesNotice(
                DisplayableText.ModGroups.ClashTitle,
                DisplayableText.ModGroups.Clash(group.Name, GetNames(result.ClashingMods)),
                DisplayableText.ModGroups.Close),
            ModGroupChangeOutcome.Overlaps => AskToReplace(group.Name, mods, result.OverlappingMembers),
            _ => DescribeFailure(result.Outcome, group.Name, mods)
        };
    }

    private FavouritesNotice AskToReplace(string groupName, IReadOnlyList<Mod> mods, IReadOnlyList<Mod> overlappingMembers) =>
        new FavouritesNotice(
            DisplayableText.ModGroups.OverlapTitle(groupName),
            DisplayableText.ModGroups.Overlap(groupName, GetNames(mods), GetNames(overlappingMembers)),
            DisplayableText.ModGroups.Cancel,
            DisplayableText.ModGroups.Replace,
            CreateAsyncCommand(DisplayableText.Actions.ModGroups.Replace, () => AddAsync(mods, overlappingMembers)));

    private static FavouritesNotice DescribeFailure(ModGroupChangeOutcome outcome, string groupName, IReadOnlyList<Mod> mods)
    {
        (string title, string text) = outcome switch
        {
            ModGroupChangeOutcome.NotConnected => (DisplayableText.ModGroups.NotConnectedTitle, DisplayableText.ModGroups.NotConnected(groupName)),
            ModGroupChangeOutcome.Gone => (DisplayableText.ModGroups.GoneTitle, DisplayableText.ModGroups.Gone(GetNames(mods), groupName)),
            _ => (DisplayableText.ModGroups.FailedTitle, DisplayableText.ModGroups.Failed(groupName))
        };

        return new FavouritesNotice(title, text, DisplayableText.ModGroups.Close);
    }

    private static List<Guid> GetIds(IReadOnlyList<Mod> mods) =>
        mods.Select(mod => mod.Id).ToList();

    private static List<string> GetNames(IReadOnlyList<Mod> mods) =>
        mods.Select(mod => mod.Name).ToList();

    // The group may have another name now, or be known for the first time.
    private void OnModGroupsChanged(ModGroupsChanged change)
    {
        OnPropertyChanged(nameof(IsAvailable));
        OnPropertyChanged(nameof(GroupName));
        OnPropertyChanged(nameof(AddText));
        OnPropertyChanged(nameof(RemoveText));
    }
}
