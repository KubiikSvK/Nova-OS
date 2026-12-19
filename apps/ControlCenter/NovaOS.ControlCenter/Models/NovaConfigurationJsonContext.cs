using System.Text.Json.Serialization;

namespace NovaOS.ControlCenter.Models;

[JsonSerializable(typeof(NovaConfiguration))]
[JsonSerializable(typeof(Dictionary<string, bool>))]
[JsonSerializable(typeof(ConfigurationSetting))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal partial class NovaConfigurationJsonContext : JsonSerializerContext
{
}
