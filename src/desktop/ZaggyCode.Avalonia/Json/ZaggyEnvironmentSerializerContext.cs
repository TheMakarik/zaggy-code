using System.Text.Json.Serialization;

namespace ZaggyCode.Avalonia.Json;

[JsonSerializable(typeof(ZaggyEnvironment))]
public sealed partial class ZaggyEnvironmentSerializerContext : JsonSerializerContext;
