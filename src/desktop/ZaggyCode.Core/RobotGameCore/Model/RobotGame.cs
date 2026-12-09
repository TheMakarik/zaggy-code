namespace ZaggyCode.Core.RobotGameCore.Model;

[XmlRoot("game")]
public sealed class RobotGame : INotifyPropertyChanged, INotifyCollectionChanged
{
    [XmlAttribute("name", Namespace = "meta")]
    public string? Name { get; set => SetField(ref field, value); }

    [XmlIgnore]
    public string? Path { get; set; }

    [XmlAttribute("description", Namespace = "meta")]
    public string? Description { get; set => SetField(ref field, value); }

    [XmlAttribute("author", Namespace = "meta")]
    public string? Author { get; set => SetField(ref field, value); }

    [XmlArray("maps-collection")]
    [XmlArrayItem("map")]
    public required ObservableCollection<RobotMap> Maps
    {
        get;
        set
        {
            var oldCollection = field;
            if (!SetField(ref field, value))
                return;

#pragma warning disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract

            if (oldCollection is not null)
                oldCollection.CollectionChanged -= OnMapsCollectionChanged;

#pragma warning restore ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract


            value.CollectionChanged += OnMapsCollectionChanged;
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    [XmlAttribute("difficulty")]
    public required Difficulty Difficulty { get; set => SetField(ref field, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    private void OnMapsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnCollectionChanged(e);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        CollectionChanged?.Invoke(this, e);
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
