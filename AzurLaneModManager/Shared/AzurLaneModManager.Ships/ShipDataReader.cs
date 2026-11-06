using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AzurLaneModManager.Ships;

/// <summary>
/// Reads a ship data file: JSON with the data's format and version and its ships, each with its skins, in <see cref="ShipData"/>'s shape (camelCase names, the skin
///  kinds and features as text).
/// It reads values a newer version of the data adds without a new format: a skin kind it does not know as <see cref="ShipSkinKind.Unknown"/>, and it leaves out a feature
///  it does not know (<see cref="ShipData.HasUnknownValues"/>).
/// </summary>
public sealed class ShipDataReader
{
    /// <summary>
    /// The highest format of ship data this build reads.
    /// A file without a format is format 1; only removing or renaming a field, or changing what one means, raises it.
    /// </summary>
    public const int HighestFormat = 1;

    private const string FormatPropertyName = "format";

    // The properties a file must have.
    // The names may be missing (a ship or skin not on that server), and so may what a skin has and its main key.
    private static readonly Dictionary<Type, HashSet<string>> RequiredProperties = new Dictionary<Type, HashSet<string>>
    {
        [typeof(ShipData)] = [nameof(ShipData.Version), nameof(ShipData.Ships)],
        [typeof(Ship)] = [nameof(Ship.Id), nameof(Ship.Skins)],
        [typeof(ShipSkin)] = [nameof(ShipSkin.Id), nameof(ShipSkin.PaintingKey), nameof(ShipSkin.Kind)]
    };

    private readonly JsonSerializerOptions _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Converters = { new KnownNameEnumConverter<ShipSkinKind>(), new KnownNameEnumConverter<ShipSkinFeature>() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { MarkRequiredProperties } }
    };

    /// <summary>
    /// The ship data in <paramref name="stream"/>, with each skin's <see cref="ShipSkin.ShipId"/> set to its ship's id.
    /// </summary>
    /// <exception cref="ShipDataTooNewException">The data is of a format higher than <see cref="HighestFormat"/>.</exception>
    /// <exception cref="InvalidDataException">
    /// The stream is not ship data: not JSON of this shape, with a format that is not a whole number from 1, without a version or ships, with a ship without skins, with a
    ///  skin of no painting key, with a main painting key that is not another main skin of its ship, or with two ships or two skins of the same id, or two skins of the
    ///  same painting key.
    /// </exception>
    public async Task<ShipData> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        ShipData? data;
        try
        {
            JsonNode? root = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            CheckFormat(root);
            data = root.Deserialize<ShipData>(_options);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The ship data is not JSON of the expected shape.", exception);
        }

        if (data is null || string.IsNullOrWhiteSpace(data.Version))
            throw new InvalidDataException("The ship data has no version.");
        if (data.Ships is null)
            throw new InvalidDataException("The ship data has no ships.");

        bool hasUnknownValues = false;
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
                if (!paintingKeys.Add(skin.PaintingKey))
                    throw new InvalidDataException($"More than one skin has the painting key {skin.PaintingKey}.");
                if (skin.Features is null)
                    throw new InvalidDataException($"Skin {skin.PaintingKey} has empty features.");

                // A kind named "Unknown" is one this build does not know either.
                if (skin.Kind == default || skin.Kind == ShipSkinKind.Unknown)
                {
                    skin.Kind = ShipSkinKind.Unknown;
                    hasUnknownValues = true;
                }

                if (skin.Features.RemoveAll(feature => feature == default) > 0)
                    hasUnknownValues = true;

                skin.ShipId = ship.Id;
            }

            CheckMainPaintingKeys(ship);
        }

        data.HasUnknownValues = hasUnknownValues;

        return data;
    }

    private static void CheckFormat(JsonNode? root)
    {
        if (root is not JsonObject rootObject || !rootObject.TryGetPropertyValue(FormatPropertyName, out JsonNode? formatNode))
            return;

        if (formatNode is not JsonValue formatValue || formatValue.GetValueKind() != JsonValueKind.Number || !formatValue.TryGetValue(out int format) || format < 1)
            throw new InvalidDataException("The ship data's format is not a whole number from 1.");
        if (format > HighestFormat)
            throw new ShipDataTooNewException(format);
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

    /// <summary>
    /// Reads an enum value from its name, ignoring case; a name the enum does not have is read as the enum's default value, which no member of these enums uses.
    /// Anything other than text is not read.
    /// </summary>
    private sealed class KnownNameEnumConverter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        private readonly Dictionary<string, TEnum> _valuesByName = Enum.GetValues<TEnum>().ToDictionary(value => value.ToString(), StringComparer.OrdinalIgnoreCase);

        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException($"A {typeof(TEnum).Name} is not text.");

            string name = reader.GetString() ?? string.Empty;

            return _valuesByName.GetValueOrDefault(name);
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
