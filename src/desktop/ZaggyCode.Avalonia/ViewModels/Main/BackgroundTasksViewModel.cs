using ObservableCollections;
using ZaggyCode.Core.BackgroundManagement.Model;

namespace ZaggyCode.Avalonia.ViewModels.Main;

public sealed partial class BackgroundTasksViewModel : ViewModelBase
{
    private readonly IBackgroundTaskNameProvider _nameProvider;
    private readonly IReadOnlyObservableDictionary<BackgroundTaskKind, BackgroundTask> _backgroundTasks;
    private readonly Dictionary<BackgroundTaskKind, BackgroundTaskItemViewModel> _items = [];
    private readonly Dictionary<BackgroundTaskKind, BackgroundTask> _tasksByKind = [];
    private readonly Dictionary<BackgroundTaskKind, Progress<BackgroundProgressMove>> _progresses = [];
    private readonly Dictionary<BackgroundTaskKind, EventHandler<BackgroundProgressMove>> _progressHandlers = [];

    [Reactive] private bool _isPopupOpen;
    [Reactive] private int _tasksCount;
    [Reactive] private bool _hasNoTasks = true;

    public ObservableCollection<BackgroundTaskItemViewModel> Tasks { get; } = [];

    public BackgroundTasksViewModel(
        IBackgroundTaskHelper backgroundTaskHelper,
        IBackgroundTaskNameProvider nameProvider)
    {
        _nameProvider = nameProvider;
        _backgroundTasks = backgroundTaskHelper.BackgroundTasks;
        _backgroundTasks.CollectionChanged += OnCollectionChanged;
        Rebuild();
    }

    [ReactiveCommand]
    private void TogglePopup() => IsPopupOpen = !IsPopupOpen;

    private void OnCollectionChanged(
        in NotifyCollectionChangedEventArgs<KeyValuePair<BackgroundTaskKind, BackgroundTask>> args)
    {
        if (!args.IsSingleItem)
        {
            Dispatcher.UIThread.Post(Rebuild);
            return;
        }

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
            {
                var kind = args.NewItem.Key;
                var task = args.NewItem.Value;
                Dispatcher.UIThread.Post(() => AddItem(kind, task));
                break;
            }
            case NotifyCollectionChangedAction.Remove:
            {
                var kind = args.OldItem.Key;
                Dispatcher.UIThread.Post(() => RemoveItem(kind));
                break;
            }
            default:
                Dispatcher.UIThread.Post(Rebuild);
                break;
        }
    }

    private void Rebuild()
    {
        foreach (var (kind, task) in _backgroundTasks)
        {
            if (IsSameTask(kind, task))
            {
                if (_items.TryGetValue(kind, out var current))
                    current.SetDescription(task.Description);
                continue;
            }

            if (_items.TryGetValue(kind, out var existing))
            {
                Unsubscribe(kind);
                existing.Reset(task.Description);
                Subscribe(kind, task);
                continue;
            }

            AddItem(kind, task);
        }

        var actualKinds = _backgroundTasks.Keys.ToHashSet();
        foreach (var kind in _items.Keys.Except(actualKinds).ToList())
            RemoveItem(kind);

        UpdateCounters();
    }

    private void AddItem(BackgroundTaskKind kind, BackgroundTask task)
    {
        if (_items.ContainsKey(kind))
            return;

        var item = new BackgroundTaskItemViewModel(kind, _nameProvider.GetName(kind), task.HasNoProgress);
        item.SetDescription(task.Description);
        _items[kind] = item;
        Tasks.Add(item);
        Subscribe(kind, task);
        UpdateCounters();
    }

    private void RemoveItem(BackgroundTaskKind kind)
    {
        Unsubscribe(kind);

        if (_items.Remove(kind, out var item))
            Tasks.Remove(item);

        UpdateCounters();
    }

    private void Subscribe(BackgroundTaskKind kind, BackgroundTask task)
    {
        _tasksByKind[kind] = task;

        if (task.Progress is not Progress<BackgroundProgressMove> progress)
            return;

        void Handler(object? sender, BackgroundProgressMove move) =>
            Dispatcher.UIThread.Post(() => Apply(kind, move));

        _progresses[kind] = progress;
        _progressHandlers[kind] = Handler;
        progress.ProgressChanged += Handler;
    }

    private void Unsubscribe(BackgroundTaskKind kind)
    {
        _tasksByKind.Remove(kind);

        _progressHandlers.Remove(kind, out var handler);
        _progresses.Remove(kind, out var progress);

        if (CanUnsubscribe(progress, handler))
            progress!.ProgressChanged -= handler;
    }

    private void Apply(BackgroundTaskKind kind, BackgroundProgressMove move)
    {
        if (_items.TryGetValue(kind, out var item))
            item.Apply(move);
    }

    private bool IsSameTask(BackgroundTaskKind kind, BackgroundTask task)
        => _tasksByKind.TryGetValue(kind, out var subscribed) && ReferenceEquals(subscribed, task);

    private static bool CanUnsubscribe(Progress<BackgroundProgressMove>? progress, EventHandler<BackgroundProgressMove>? handler)
        => progress is not null && handler is not null;

    private void UpdateCounters()
    {
        TasksCount = Tasks.Count;
        HasNoTasks = TasksCount == 0;
    }
}
