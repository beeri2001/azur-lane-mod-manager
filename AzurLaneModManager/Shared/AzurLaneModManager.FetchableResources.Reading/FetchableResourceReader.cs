using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AzurLaneModManager.FetchableResources.Reading;

/// <summary>
/// Reads the file of one kind of fetchable resource: JSON with the data's format and version and its items, in <typeparamref name="TData"/>'s shape (camelCase names).
/// It refuses a file of a higher format than this build reads, one without a version, and one without a property the reader requires; each reader checks the rest
///  of what its data needs (<see cref="CheckData"/>).
/// A file without a format is format 1; only removing or renaming a field, or changing what one means, raises it.
/// </summary>
public abstract class FetchableResourceReader<TData> where TData : class, IFetchableResourceData
{
    private const string FormatPropertyName = "format";

    private readonly string _dataName;
    private readonly int _highestFormat;
    private readonly IReadOnlyDictionary<Type, HashSet<string>> _requiredProperties;
    private readonly JsonSerializerOptions _options;

    /// <param name="dataName">What the data is called in messages, such as "ship data".</param>
    /// <param name="highestFormat">The highest format of the data this build reads.</param>
    /// <param name="requiredProperties">The properties a file must have, by the type that has them.</param>
    /// <param name="converters">How the values that are not plain JSON are read; none for data of plain JSON only.</param>
    protected FetchableResourceReader(string dataName, int highestFormat, IReadOnlyDictionary<Type, HashSet<string>> requiredProperties, IEnumerable<JsonConverter> converters)
    {
        _dataName = dataName;
        _highestFormat = highestFormat;
        _requiredProperties = requiredProperties;

        _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { MarkRequiredProperties } }
        };
        foreach (JsonConverter converter in converters)
            _options.Converters.Add(converter);
    }

    /// <summary>
    /// The data in <paramref name="stream"/>, checked and filled in by <see cref="CheckData"/>.
    /// </summary>
    /// <exception cref="FetchableResourceFormatTooNewException">The data is of a format higher than this build reads.</exception>
    /// <exception cref="InvalidDataException">
    /// The stream is not this data: not JSON of its shape, with a format that is not a whole number from 1, without a version, or refused by <see cref="CheckData"/>.
    /// </exception>
    public async Task<TData> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        TData? data;
        try
        {
            JsonNode? root = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            CheckFormat(root);
            data = root.Deserialize<TData>(_options);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"The {_dataName} is not JSON of the expected shape.", exception);
        }

        if (data is null || string.IsNullOrWhiteSpace(data.Version))
            throw new InvalidDataException($"The {_dataName} has no version.");

        CheckData(data);

        return data;
    }

    /// <summary>
    /// Check what the JSON's shape does not say about <paramref name="data"/>, and fill in what the file leaves out, such as each item's link to the item that
    ///  holds it.
    /// </summary>
    /// <exception cref="InvalidDataException">The data breaks one of its rules.</exception>
    protected abstract void CheckData(TData data);

    private void CheckFormat(JsonNode? root)
    {
        if (root is not JsonObject rootObject || !rootObject.TryGetPropertyValue(FormatPropertyName, out JsonNode? formatNode))
            return;

        if (formatNode is not JsonValue formatValue || formatValue.GetValueKind() != JsonValueKind.Number || !formatValue.TryGetValue(out int format) || format < 1)
            throw new InvalidDataException($"The {_dataName}'s format is not a whole number from 1.");
        if (format > _highestFormat)
            throw new FetchableResourceFormatTooNewException(_dataName, format, _highestFormat);
    }

    private void MarkRequiredProperties(JsonTypeInfo typeInfo)
    {
        if (!_requiredProperties.TryGetValue(typeInfo.Type, out HashSet<string>? requiredNames))
            return;

        foreach (JsonPropertyInfo property in typeInfo.Properties)
        {
            if (property.AttributeProvider is MemberInfo member && requiredNames.Contains(member.Name))
                property.IsRequired = true;
        }
    }
}
