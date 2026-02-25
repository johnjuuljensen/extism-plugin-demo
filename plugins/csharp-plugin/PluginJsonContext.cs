#nullable enable
using System.Text.Json.Serialization;

namespace CsharpPlugin;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = [typeof(UndefinableConverterFactory)]
)]
[JsonSerializable(typeof(ContactDto))]
[JsonSerializable(typeof(PluginResult))]
internal partial class PluginJsonContext : JsonSerializerContext { }
