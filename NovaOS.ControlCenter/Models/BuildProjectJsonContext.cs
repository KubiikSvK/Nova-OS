using System.Text.Json.Serialization;
using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Models;

[JsonSerializable(typeof(BuildProject))]
[JsonSerializable(typeof(List<Guid>))]
[JsonSerializable(typeof(WindowsSourceSelection))]
[JsonSerializable(typeof(OutputOptions))]
[JsonSerializable(typeof(BuildManifest))]
[JsonSerializable(typeof(NovaConfiguration))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal partial class BuildProjectJsonContext : JsonSerializerContext
{
}
