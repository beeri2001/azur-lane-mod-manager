namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The mod server answered, and refused a step of an upload or an edit for a reason it can name (<see cref="Refusal"/>).
/// </summary>
public sealed class ModServerRefusedException : Exception
{
    public ModServerRefusal Refusal { get; }

    /// <summary>
    /// The body of the mod server's answer, which can hold more about the refusal; empty when it sent none.
    /// </summary>
    public string Answer { get; }

    public ModServerRefusedException(ModServerRefusal refusal, string answer) : base($"The mod server refused the step: {refusal}.")
    {
        Refusal = refusal;
        Answer = answer;
    }
}
