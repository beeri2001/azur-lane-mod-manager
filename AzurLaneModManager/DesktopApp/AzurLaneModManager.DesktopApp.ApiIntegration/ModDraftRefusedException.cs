namespace AzurLaneModManager.DesktopApp.ApiIntegration;

/// <summary>
/// The mod server answered, and refused a step of a draft for a reason it can name (<see cref="Refusal"/>).
/// </summary>
public sealed class ModDraftRefusedException : Exception
{
    public ModDraftRefusal Refusal { get; }

    public ModDraftRefusedException(ModDraftRefusal refusal) : base($"The mod server refused the draft's step: {refusal}.")
    {
        Refusal = refusal;
    }
}
