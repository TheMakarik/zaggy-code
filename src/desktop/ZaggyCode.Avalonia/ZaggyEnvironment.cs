namespace ZaggyCode.Avalonia;

public sealed record ZaggyEnvironment(
    string AppDirectory,
    string TempDirectory,
    string ConfigDirectory,
    string DataDirectory,
    string StateDirectory,
    string CacheDirectory)
{
    private const string FolderName = "zaggy";

    public static ZaggyEnvironment Resolve() =>
        OperatingSystem.IsWindows() ? ResolveWindows() :
        OperatingSystem.IsLinux() ? ResolveLinux() :
        throw new InvalidOperationException($"Unsupported platform: {Environment.OSVersion.Platform}");

    private static ZaggyEnvironment ResolveWindows()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var root = Path.Join(appData, FolderName);

        return new ZaggyEnvironment(
            AppContext.BaseDirectory,
            Path.Join(Environment.GetEnvironmentVariable("TEMP") ?? Path.GetTempPath(), FolderName),
            root,
            root,
            root,
            Path.Join(root, "cache"));
    }

    private static ZaggyEnvironment ResolveLinux()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return new ZaggyEnvironment(
            AppContext.BaseDirectory,
            ResolveLinuxTempDirectory(),
            Path.Join(GetXdgDirectory("XDG_CONFIG_HOME", home, ".config"), FolderName),
            Path.Join(GetXdgDirectory("XDG_DATA_HOME", home, ".local", "share"), FolderName),
            Path.Join(GetXdgDirectory("XDG_STATE_HOME", home, ".local", "state"), FolderName),
            Path.Join(GetXdgDirectory("XDG_STATE_HOME", home, ".local", "state", "cache"), FolderName));
    }

    private static string ResolveLinuxTempDirectory()
    {
        var runtimeDirectory = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        if (!string.IsNullOrEmpty(runtimeDirectory))
            return Path.Join(runtimeDirectory, FolderName);

        return Path.Join(Path.GetTempPath(), $"{FolderName}-{Environment.UserName}");
    }

    private static string GetXdgDirectory(string variable, string home, params string[] fallbackSegments)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrEmpty(value)
            ? Path.Join([home, .. fallbackSegments])
            : value;
    }
}
