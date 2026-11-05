namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The mod server answered, and refused a step of an upload or an edit for a reason it can name (<see cref="Refusal"/>).
/// </summary>
public sealed class ModServerRefusedException : Exception
{
    public ModServerRefusal Refusal { get; }

    public ModServerRefusedException(ModServerRefusal refusal) : base($"The mod server refused the step: {refusal}.")
    {
        Refusal = refusal;
    }
}
