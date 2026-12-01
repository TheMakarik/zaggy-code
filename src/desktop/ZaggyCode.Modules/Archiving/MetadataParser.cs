namespace ZaggyCode.Modules.Archiving;

public sealed class MetadataParser(IOptions<MetadataOptions> options, ILogger<MetadataParser> logger) : IMetadataParser
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        // Контекст покрывает рабочие типы метаданных, рефлексия — запасной путь для прочих.
        TypeInfoResolver = JsonTypeInfoResolver.Combine(
            ThemeMetadataSerializerContext.Default,
            new DefaultJsonTypeInfoResolver())
    };

    public async Task<T> ParseAsync<T>(Func<ValueTask<Stream>> getStreamLazyFunction, string filePath) where T : ArchiveMetadata
    {
        await using var stream = await getStreamLazyFunction();
        var metadata = await JsonSerializer.DeserializeAsync<T>(stream, SerializerOptions)
                       ?? throw new InvalidOperationException("Не удалось десериализовать метаданные темы");

        logger.LogDebug("Прочитан мета файл: {metadata}", JsonSerializer.Serialize(metadata, SerializerOptions));
        return metadata;
    }

    public async Task<string> SelectMetadataFileAsync(IAsyncEnumerable<string> files)
    {
        var metadataFile = await files.FirstOrDefaultAsync(file =>
            file == options.Value.MetadataFile ||
            file.EndsWith($"/{options.Value.MetadataFile}", StringComparison.Ordinal));
        
        return metadataFile ?? throw new FileNotFoundException($"Archive does not contain {options.Value.MetadataFile}");
    }
}
