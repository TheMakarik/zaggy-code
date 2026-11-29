using Avalonia;

namespace ZaggyCode.Avalonia.Views.Controls;

public static class AssetPaths
{
    public static string Get(string key)
        => Path.Join(AppContext.BaseDirectory, GetRelativePath(key));

    private static string GetRelativePath(string key)
    {
        if (Application.Current?.TryFindResource(key, out var value) == true && value is string path)
            return path;

        throw new InvalidOperationException($"Ресурс ассета «{key}» не найден");
    }
}
