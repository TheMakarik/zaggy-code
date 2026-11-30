namespace ZaggyCode.Avalonia.ViewModels.Settings;

public sealed class GeneralSettingsViewModel : ViewModelBase
{
    private readonly ISettingsStorage<ViewSettings> _viewStorage;

    public GeneralSettingsViewModel(ISettingsStorage<ViewSettings> viewStorage)
    {
        _viewStorage = viewStorage;
        viewStorage.Value.PropertyChanged += (_, _) =>
        {
            this.RaisePropertyChanged(nameof(CloseSettingsOnSave));
            this.RaisePropertyChanged(nameof(HasChanges));
        };
    }

    public bool HasChanges => _viewStorage.HasChanges;

    public bool CloseSettingsOnSave
    {
        get => _viewStorage.Value.CloseSettingsOnSave;
        set
        {
            if (value == _viewStorage.Value.CloseSettingsOnSave)
                return;

            _viewStorage.Value.CloseSettingsOnSave = value;
            this.RaisePropertyChanged();
        }
    }
}
