using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AzurLaneModManager.Ships;

/// <summary>
/// Reads a ship data file: JSON with the data's version and its ships, each with its skins, in <see cref="ShipData"/>'s
/// shape (camelCase names, the skin kinds as text).
/// </summary>
public sealed class ShipDataReader
{
    // The properties a file must have. The names may be missing (a ship or skin not on that server), and so may what a skin
    // has and its main key.
    private static readonly Dictionary<Type, HashSet<string>> RequiredProperties = new Dictionary<Type, HashSet<string>>
    {
        [typeof(ShipData)] = [nameof(ShipData.Version), nameof(ShipData.Ships)],
        [typeof(Ship)] = [nameof(Ship.Id), nameof(Ship.Skins)],
        [typeof(ShipSkin)] = [nameof(ShipSkin.Id), nameof(ShipSkin.PaintingKey), nameof(ShipSkin.Kind)]
    };

    private readonly JsonSerializerOptions _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { MarkRequiredProperties } }
    };

    /// <summary>
    /// The ship data in <paramref name="stream"/>, with each skin's <see cref="ShipSkin.ShipId"/> set to its ship's id.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The stream is not ship data: not JSON of this shape, without a version or ships, with a ship without skins, with a
    /// skin of no painting key, of an unknown kind or with an unknown feature, with a main painting key that is not another
    /// main skin of its ship, or with two ships or two skins of the same id, or two skins of the same painting key.
    /// </exception>
    public async Task<ShipData> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        ShipData? data;
        try
        {
            data = await JsonSerializer.DeserializeAsync<ShipData>(stream, _options, cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The ship data is not JSON of the expected shape.", exception);
        }

        if (data is null || string.IsNullOrWhiteSpace(data.Version))
            throw new InvalidDataException("The ship data has no version.");
        if (data.Ships is null)
            throw new InvalidDataException("The ship data has no ships.");

        HashSet<int> shipIds = [];
        HashSet<int> skinIds = [];
        HashSet<string> paintingKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (Ship? ship in data.Ships)
        {
            if (ship is null || ship.Skins is null)
                throw new InvalidDataException("The ship data has a ship without skins.");
            if (!shipIds.Add(ship.Id))
                throw new InvalidDataException($"More than one ship has the id {ship.Id}.");

            foreach (ShipSkin? skin in ship.Skins)
            {
                if (skin is null)
                    throw new InvalidDataException($"Ship {ship.Id} has an empty skin.");
                if (!skinIds.Add(skin.Id))
                    throw new InvalidDataException($"More than one skin has the id {skin.Id}.");
                if (string.IsNullOrWhiteSpace(skin.PaintingKey))
                    throw new InvalidDataException($"Skin {skin.Id} of ship {ship.Id} has no painting key.");
                if (!Enum.IsDefined(skin.Kind))
                    throw new InvalidDataException($"Skin {skin.PaintingKey} has no known kind.");
                if (!paintingKeys.Add(skin.PaintingKey))
                    throw new InvalidDataException($"More than one skin has the painting key {skin.PaintingKey}.");

                if (skin.Features is null)
                    throw new InvalidDataException($"Skin {skin.PaintingKey} has empty features.");
                if (!skin.Features.All(Enum.IsDefined))
                    throw new InvalidDataException($"Skin {skin.PaintingKey} has an unknown feature.");

                skin.ShipId = ship.Id;
            }

            CheckMainPaintingKeys(ship);
        }

        return data;
    }

    private static void CheckMainPaintingKeys(Ship ship)
    {
        foreach (ShipSkin skin in ship.Skins)
        {
            if (skin.MainPaintingKey is null)
                continue;

            ShipSkin? mainSkin = ship.Skins.FirstOrDefault(otherSkin => otherSkin.PaintingKey == skin.MainPaintingKey);
            if (mainSkin is null || mainSkin == skin || mainSkin.MainPaintingKey is not null)
                throw new InvalidDataException($"Skin {skin.PaintingKey} has the main painting key {skin.MainPaintingKey}, which is not another main skin of its ship.");
        }
    }

    private static void MarkRequiredProperties(JsonTypeInfo typeInfo)
    {
        if (!RequiredProperties.TryGetValue(typeInfo.Type, out HashSet<string>? requiredNames))
            return;

        foreach (JsonPropertyInfo property in typeInfo.Properties)
        {
            if (property.AttributeProvider is MemberInfo member && requiredNames.Contains(member.Name))
                property.IsRequired = true;
        }
    }
}
