using ZaggyCode.Core.Theming.Model;

namespace ZaggyCode.Modules.Data.Json;

[JsonSerializable(typeof(ThemeMetadata))]
public sealed partial class ThemeMetadataSerializerContext : JsonSerializerContext;
