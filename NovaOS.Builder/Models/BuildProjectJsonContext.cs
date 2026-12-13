using System.Text.Json.Serialization;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Shared.Contracts;

namespace NovaOS.Builder.Models;

[JsonSerializable(typeof(BuildProject))]
[JsonSerializable(typeof(List<Guid>))]
[JsonSerializable(typeof(WindowsSourceSelection))]
[JsonSerializable(typeof(WindowsImageIndexInfo))]
[JsonSerializable(typeof(List<WindowsImageIndexInfo>))]
[JsonSerializable(typeof(OutputOptions))]
[JsonSerializable(typeof(BuildManifest))]
[JsonSerializable(typeof(NovaConfiguration))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal partial class BuildProjectJsonContext : JsonSerializerContext
{
}
