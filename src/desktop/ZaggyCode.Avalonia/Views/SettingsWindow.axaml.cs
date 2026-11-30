using Avalonia.Platform.Storage;
namespace ZaggyCode.Avalonia.Views;

public partial class SettingsWindow : ReactiveWindow<SettingsViewModel>
{
    private bool _closeConfirmed;
    public SettingsWindow()
    {
        InitializeComponent();
        this.ApplyZaggyIcon();

        HeaderBar.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        };

        MinimizeButton.Click += (_, __) => WindowState = WindowState.Minimized;
        MaximizeButton.Click += (_, __) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        CloseButton.Click += (_, __) =>
        {
            if (ViewModel is { HasChanges: true })
                _ = HandleCloseWithUnsavedChangesAsync();
            else
                Close();
        };

        PropertyChanged += (_, args) =>
        {
            if (args.Property.Name == nameof(WindowState))
            {
                MaximizeIcon.Kind = WindowState == WindowState.Maximized
                    ? Material.Icons.MaterialIconKind.WindowRestore
                    : Material.Icons.MaterialIconKind.WindowMaximize;
            }
        };

        MessageBus.Current.Listen<SettingsSavedMessage>()
            .Where(message => !message.ShowInMainWindow)
            .Subscribe(_ => Dispatcher.UIThread.Post(() => SettingsToast.Show("Настройки сохранены")));

        MessageBus.Current.Listen<ThemeCopiedMessage>()
            .Subscribe(message => Dispatcher.UIThread.Post(() => SettingsToast.Show(message.Text)));

        MessageBus.Current.Listen<SettingsResetMessage>()
            .Subscribe(_ => Dispatcher.UIThread.Post(() => SettingsToast.Show("Настройки сброшены")));

        this.DataContextChanged += (_, _) =>
        {
            if (ViewModel is null)
                return;

            ViewModel.CloseSettingsInteraction.RegisterHandler(context =>
            {
                Close();
                context.SetOutput(Unit.Default);
            });

            ViewModel.PickThemeFileInteraction.RegisterHandler(async context =>
            {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Импорт темы",
                    AllowMultiple = false,
                    FileTypeFilter = [new FilePickerFileType("Темы Загги") { Patterns = ["*.zct"] }]
                });

                context.SetOutput(files.Count > 0 ? files[0].TryGetLocalPath() : null);
            });
        };
    }

    protected override void OnClosing(WindowClosingEventArgs eventArgs)
    {
        base.OnClosing(eventArgs);

        if (ShouldSkipCloseConfirmation(eventArgs))
            return;

        eventArgs.Cancel = true;

        _ = HandleCloseWithUnsavedChangesAsync();
    }

    private bool ShouldSkipCloseConfirmation(WindowClosingEventArgs eventArgs)
        => _closeConfirmed || eventArgs.IsProgrammatic || !HasUnsavedChanges();

    private bool HasUnsavedChanges()
        => ViewModel is { HasChanges: true };

    private static bool ShouldSaveOnConfirm(bool? result, SettingsViewModel? viewModel)
        => result == true && viewModel is not null;

    private async Task HandleCloseWithUnsavedChangesAsync()
    {
        var confirmationWindow = new ConfirmSaveSettingsChangesWindow
        {
            DataContext = new ConfirmSaveSettingsChangesViewModel()
        };
        var result = await confirmationWindow.ShowDialogDimmedAsync<bool?>(this);

        if (ShouldSaveOnConfirm(result, ViewModel))
            ViewModel!.SaveSettingsCommand.Execute(new RxVoid()).Subscribe();
        else if (ViewModel is not null)
            await ViewModel.RevertAllChangesAsync();

        _closeConfirmed = true;
        Close();
    }

}
