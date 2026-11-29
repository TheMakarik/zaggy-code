using System.Text.Json;
using ZaggyCode.Core.LanguageRuntime.Interfaces;

namespace ZaggyCode.Avalonia;

public sealed class Bootstrapper
{
    private static ZaggyEnvironment? _environment;

    public async Task<IHost> LoadApplicationAsync()
    {
        SetEnvironmentVariables();

        var builder = Host.CreateApplicationBuilder(args: Environment.GetCommandLineArgs());

        builder.Configuration.AddJsonFile("appsettings.json");

        Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(builder.Configuration).CreateLogger();

        Assembly[] assemblies =
        [
            typeof(StateSettings).Assembly,
            typeof(GameCodeStorage).Assembly,
            typeof(Bootstrapper).Assembly
        ];

        builder.Services.AddSingleton(typeof(XmlSerializer<>), typeof(XmlSerializer<>));
        builder.Services.AddHostedService<LoggingCompressHostedService>();

        builder.Services.Scan(selector => selector
            .FromAssemblies(assemblies)
            .AddClasses(c => c.AssignableTo<ViewModelBase>().Where(t => t != typeof(SettingsViewModel)))
            .AsSelf()
            .WithSingletonLifetime()

            .AddClasses(c => c.AssignableTo<IDisposable>().Where(t => !typeof(ILanguageRunner).IsAssignableFrom(t)))
            .AsImplementedInterfaces()
            .WithScopedLifetime()

            .AddClasses(c => c.AssignableTo<IAsyncDisposable>().Where(t => !typeof(ILanguageRunner).IsAssignableFrom(t)))
            .AsImplementedInterfaces()
            .WithScopedLifetime()

            .AddClasses(c => c.WithAttribute<LanguageAttribute>())
            .AsImplementedInterfaces()
            .WithServiceKey(type => type.GetCustomAttribute<LanguageAttribute>()!.Language)
            .WithSingletonLifetime()

            .AddClasses(c => c.Where(t =>
                !t.IsAssignableTo(typeof(IDisposable)) &&
                !t.IsAssignableTo(typeof(IAsyncDisposable)) &&
                !t.IsAssignableTo(typeof(ViewModelBase)) &&
                !t.IsDefined(typeof(LanguageAttribute), false)))
            .AsImplementedInterfaces()
            .WithSingletonLifetime()
        );

        // Настройки должны перечитывать текущие значения при каждом открытии,
        // поэтому регистрируем их как transient, а не singleton из Scan.
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services
            .AddPythonSettingsStorage()
            .AddCSharpSettingsStorage()
            .AddStateSettingsStorage()
            .AddViewSettingsStorage()
            .AddThemeSettingsStorage();

        builder.Logging
            .ClearProviders()
            .AddSerilog(Log.Logger, dispose: true);

        builder
            .AddOptions<FontSizeOptions>()
            .AddOptions<CodeThemeDisplayNameOptions>()
            .AddOptions<CodeThemeIconOptions>()
            .AddOptions<PopupOptions>()
            .AddOptions<DefaultStateSettings>()
            .AddOptions<DefaultViewSettings>()
            .AddOptions<DefaultThemeSettings>()
            .AddOptions<StorageOptions>()
            .AddOptions<BackgroundTaskNameOptions>()
            .AddOptions<SpeedMillisecondsOptions>()
            .AddOptions<MetadataOptions>()
            .AddOptions<TempOptions>()
            .AddOptions<LoggingCompressOptions>()
            .AddOptions<PythonScriptsOptions>()
            .AddOptions<PythonDefaultSettingsOptions>()
            .AddOptions<CSharpDefaultSettingsOptions>()
            .AddOptions<MapAnimationOptions>()
            .AddOptions<MapOptions>()
            .AddOptions<PythonValidationOptions>()
            .AddOptions<ThemeOptions>()
            .AddOptions<ThemeColorDisplayNameOptions>()
            .AddOptions<AboutOptions>()
            .AddOptions<LoadingOptions>();

        
        builder.Services.AddSingleton<IArchiveCompressor, TarBZip2ArchiveCompressor>();

        // Прокси создаются до готовности контролов главного окна, поэтому инстансы
        // заполняются через Attach после инициализации MainWindow.
        builder.Services.AddSingleton<RobotGameEditorProxy>();
        builder.Services.AddSingleton<IRobotGameEditorProxy>(provider => provider.GetRequiredService<RobotGameEditorProxy>());
        builder.Services.AddSingleton<RobotGameTerminalProxy>();
        builder.Services.AddSingleton<IRobotGameTerminalProxy>(provider => provider.GetRequiredService<RobotGameTerminalProxy>());
        builder.Services.AddSingleton<RobotGameMapProxy>();
        builder.Services.AddSingleton<IRobotGameMapProxy>(provider => provider.GetRequiredService<RobotGameMapProxy>());
        
        Log.Information("Зарегистрированно {количество} сервисов", builder.Services.Count);
        var app = builder.Build();

        await using (var scope = app.Services.CreateAsyncScope())
        {
#if DEBUG
            try
            {
#endif
                var storageFacade = scope.ServiceProvider.GetRequiredService<IStorageFacade>();
                await storageFacade.LoadAllAsync();
#if DEBUG
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
#endif
        }

        Log.Information("Среда: {с}", JsonSerializer.Serialize(_environment, ZaggyEnvironmentSerializerContext.Default.ZaggyEnvironment));

        // Тема загружается до показа главного окна, чтобы окно сразу отрисовалось в нужных цветах.
        await ApplySavedThemeAsync(app.Services);

        _ = app.RunAsync();

        return app;
    }

    private static async Task ApplySavedThemeAsync(IServiceProvider services)
    {
        try
        {
            await services.GetRequiredService<IThemeApplier>().ApplySavedThemeAsync();
        }
        catch (Exception e)
        {
            Log.Logger.Error(e, "Не удалось применить стартовую тему");
        }
    }

    private static void SetEnvironmentVariables()
    {
        _environment = ZaggyEnvironment.Resolve();

        SetVariable("ZAGGY_APP", _environment.AppDirectory);
        SetVariable("ZAGGY_TEMP", _environment.TempDirectory);
        SetVariable("ZAGGY_CONFIG", _environment.ConfigDirectory);
        SetVariable("ZAGGY_DATA", _environment.DataDirectory);
        SetVariable("ZAGGY_STATE", _environment.StateDirectory);
        SetVariable("ZAGGY_CACHE", _environment.CacheDirectory);
    }

    private static void SetVariable(string name, string directory)
    {
        Directory.CreateDirectory(directory);
        Environment.SetEnvironmentVariable(name, directory);
    }
}
