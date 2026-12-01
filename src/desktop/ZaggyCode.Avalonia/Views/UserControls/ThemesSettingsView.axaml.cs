using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;

namespace ZaggyCode.Avalonia.Views.UserControls;

public partial class ThemesSettingsView : ReactiveUserControl<AppearanceSettingsViewModel>
{
    public ThemesSettingsView()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is not AppearanceSettingsViewModel viewModel)
                return;

            if (TryGetRootMenu(out var rootMenu))
                rootMenu!.DataContext = viewModel;

            viewModel.OpenThemeEditor.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this) is not Window owner)
                {
                    context.SetOutput(Unit.Default);
                    return;
                }

                var window = new ThemeEditorWindow
                {
                    WindowDecorations = owner.WindowDecorations,
                    DataContext = context.Input
                };

                await window.ShowDialogDimmedAsync(owner);
                context.SetOutput(Unit.Default);
            });

            viewModel.OpenAddTheme.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this) is not Window owner)
                {
                    context.SetOutput(null);
                    return;
                }

                var window = new AddThemeWindow
                {
                    WindowDecorations = owner.WindowDecorations,
                    DataContext = context.Input
                };

                context.SetOutput(await window.ShowDialogDimmedAsync<NewThemeRequest?>(owner));
            });

            viewModel.ShowThemeFileInteraction.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this)?.Launcher is not { } launcher)
                {
                    context.SetOutput(Unit.Default);
                    return;
                }

                var directory = Path.GetDirectoryName(context.Input);
                if (directory is not null)
                    await launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(directory));

                context.SetOutput(Unit.Default);
            });

            viewModel.CopyThemeFileInteraction.RegisterHandler(async context =>
            {
                if (TopLevel.GetTopLevel(this) is not { } topLevel)
                {
                    context.SetOutput(Unit.Default);
                    return;
                }

                var file = await topLevel.StorageProvider.TryGetFileFromPathAsync(context.Input);
                var clipboard = topLevel.Clipboard;

                if (CanCopyFile(file, clipboard))
                    await clipboard!.SetFileAsync(file);

                context.SetOutput(Unit.Default);
            });
        };
    }

    private bool TryGetRootMenu(out ContextMenu? rootMenu)
    {
        rootMenu = null;

        if (Content is not ScrollViewer { Content: StackPanel rootPanel })
            return false;

        rootMenu = rootPanel.ContextMenu;
        return rootMenu is not null;
    }

    private static bool CanCopyFile(IStorageFile? file, IClipboard? clipboard)
        => file is not null && clipboard is not null;
}
