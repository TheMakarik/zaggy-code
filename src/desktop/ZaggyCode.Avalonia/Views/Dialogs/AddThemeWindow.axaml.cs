using Avalonia.Platform.Storage;
namespace ZaggyCode.Avalonia.Views.Dialogs;

public partial class AddThemeWindow : Window
{
    public AddThemeWindow()
    {
        InitializeComponent();
        this.ApplyThemeDecorations();
        this.ApplyZaggyIcon();

        this.GetObservable(Window.WindowDecorationsProperty)
            .Subscribe(decorations => CustomTitleBar.IsVisible = decorations != WindowDecorations.Full);

        this.EnableWindowDrag();

        CustomTitleBar.CloseRequested += (_, _) => Close(null);

        DataContextChanged += (_, _) =>
        {
            if (DataContext is not AddThemeViewModel viewModel)
                return;

            viewModel.CloseInteraction.RegisterHandler(context =>
            {
                Close(context.Input);
                context.SetOutput(Unit.Default);
            });

            viewModel.PickFileInteraction.RegisterHandler(async context =>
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
}
