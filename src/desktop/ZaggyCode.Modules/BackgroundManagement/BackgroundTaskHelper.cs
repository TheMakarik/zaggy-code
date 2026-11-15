namespace ZaggyCode.Modules.BackgroundManagement;

//#:NO_AI
public sealed class BackgroundTaskHelper(
    IBackgroundTaskNameProvider taskNames,
    ILogger<IBackgroundTaskHelper> logger) : IBackgroundTaskHelper
{
    private readonly ObservableDictionary<BackgroundTaskKind, BackgroundTask> _backgroundTasks = [];

    public IReadOnlyObservableDictionary<BackgroundTaskKind, BackgroundTask> BackgroundTasks => _backgroundTasks;

    public BackgroundTask StartBackground(BackgroundTaskStartDto startDto)
    {
        var backgroundTask = startDto.StartAsBackgroundTask();
        var progressSubscription = SubscribeProgress(backgroundTask);

        _backgroundTasks[startDto.Kind] = backgroundTask;

        logger.LogDebug("Фоновая задача «{name}» запущена: {description}",
            taskNames.GetName(startDto.Kind),
            startDto.Description);

        backgroundTask.Task.ContinueWith(task =>
        {
            progressSubscription?.Dispose();

            logger.LogDebug("Заканчивается выполнение фоновой задачи «{name}»: {description}",
                taskNames.GetName(backgroundTask.Kind),
                backgroundTask.Description);

            if (_backgroundTasks.TryGetValue(startDto.Kind, out var currentTask) && currentTask.Task == task)
                _backgroundTasks.Remove(startDto.Kind);
        });

        return backgroundTask;
    }

    private ProgressSubscription? SubscribeProgress(BackgroundTask backgroundTask)
    {
        if (backgroundTask.Progress is not Progress<BackgroundProgressMove> progress)
            return null;

        progress.ProgressChanged += Handler;
        return new ProgressSubscription(progress, Handler);

        void Handler(object? sender, BackgroundProgressMove move)
        {
            backgroundTask.Description = move.DescriptionOfNextMove;

            if (backgroundTask.HasNoProgress)
            {
                logger.LogDebug("Фоновая задача «{name}»: {description} (анимация)",
                    taskNames.GetName(move.Kind),
                    move.DescriptionOfNextMove);
                return;
            }

            logger.LogDebug("Фоновая задача «{name}»: {description} — выполнено {percent:0}%",
                taskNames.GetName(move.Kind),
                move.DescriptionOfNextMove,
                move.NewPercent);
        }
    }
}
