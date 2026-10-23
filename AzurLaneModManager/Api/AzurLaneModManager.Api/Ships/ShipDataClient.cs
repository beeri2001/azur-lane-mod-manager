using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// Downloads a ship data file and reads it.
/// </summary>
public sealed class ShipDataClient
{
    private readonly HttpClient _httpClient;
    private readonly ShipDataReader _shipDataReader;

    public ShipDataClient(HttpClient httpClient, ShipDataReader shipDataReader)
    {
        _httpClient = httpClient;
        _shipDataReader = shipDataReader;

        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("AzurLaneModManager");
    }

    /// <summary>
    /// The ship data in the file at <paramref name="address"/>.
    /// </summary>
    /// <exception cref="HttpRequestException">The address could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The address did not answer in time.</exception>
    /// <exception cref="InvalidDataException">The file is not ship data.</exception>
    public async Task<ShipData> FetchAsync(Uri address, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);

        return await _shipDataReader.ReadAsync(stream, cancellationToken);
    }
}
