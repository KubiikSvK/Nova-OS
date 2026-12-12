using System.Text.Json.Serialization;

namespace NovaOS.Builder.Models;

[JsonSerializable(typeof(NovaConfiguration))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal partial class NovaConfigurationJsonContext : JsonSerializerContext
{
}