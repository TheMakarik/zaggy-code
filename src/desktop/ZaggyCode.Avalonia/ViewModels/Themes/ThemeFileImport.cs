namespace ZaggyCode.Avalonia.ViewModels.Themes;

//#:NO_AI
public static class ThemeFileImport
{
    public static string BuildTargetPath(string folder, string extension, string fileName)
    {
        var targetPath = Path.Join(folder, fileName);

        if (!File.Exists(targetPath))
            return targetPath;

        var name = Path.GetFileNameWithoutExtension(fileName);

        for (var index = 2; ; index++)
        {
            targetPath = Path.Join(folder, $"{name} ({index}){extension}");

            if (!File.Exists(targetPath))
                return targetPath;
        }
    }
}
