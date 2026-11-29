namespace ZaggyCode.Avalonia.Views.UserControls;

public sealed partial class BackgroundTasksControl : ReactiveUserControl<BackgroundTasksViewModel>
{
    public BackgroundTasksControl()
    {
        InitializeComponent();
        ViewModel = App.Services.GetRequiredService<BackgroundTasksViewModel>();
    }
}
