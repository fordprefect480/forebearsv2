using System.Text.Json;
using System.Text.Json.Serialization;

namespace Forebears.Generator.Site;

/// <summary>
/// Data for the browser's own code. It is a script, not a data file, because browsers do not let a page opened from a
/// folder load data files. Anything null is left out.
/// </summary>
public static class DataScript
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <param name="name">What the scripts call the data, such as "treeData".</param>
    public static string Create(string name, object data) => $"const {name} = {JsonSerializer.Serialize(data, SerializerOptions)};\n";
}
