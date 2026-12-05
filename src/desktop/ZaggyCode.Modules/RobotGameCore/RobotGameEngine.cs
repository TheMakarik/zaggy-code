namespace ZaggyCode.Modules.RobotGameCore;

public sealed class RobotGameEngine(
    RobotGameState state,
    IRobotExecutor executor,
    ILanguageRunner languageRunner,
    IRobotGameMapProxy mapProxy,
    IRobotGameEditorProxy editorProxy,
    IBackgroundTaskHelper backgroundTaskHelper,
    ILogger<RobotGameEngine> logger) : IRobotGameEngine
{
    public RobotGameState State { get; } = state;

    public Task<RobotGameResult> ExecuteAsync(
        string code,
        CancellationToken cancellationToken = default,
        ExecutionType executionType = ExecutionType.ExecuteWithProxies)
    {
        var completion = new TaskCompletionSource<RobotGameResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        backgroundTaskHelper.StartBackground(new BackgroundTaskStartDto
        {
            Kind = BackgroundTaskKind.LanguageExecution,
            HasNoProgress = true,
            FirstDescription = "Выполнение кода",
            Description = "Выполнение кода",
            DelegateToStart = async _ =>
            {
                try
                {
                    completion.TrySetResult(await ExecuteCoreAsync(code, cancellationToken, executionType));
                }
                catch (OperationCanceledException)
                {
                    completion.TrySetCanceled(cancellationToken);
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            }
        });

        return completion.Task;
    }

    private async Task<RobotGameResult> ExecuteCoreAsync(
        string code,
        CancellationToken cancellationToken,
        ExecutionType executionType)
    {
        var useProxies = executionType == ExecutionType.ExecuteWithProxies;
        var progress = new RobotGameRunProgress();

        State.IsRunning = true;
        State.PropertyChanged += OnStatePropertyChanged;
        languageRunner.Speed = State.Speed;

        if (useProxies)
            mapProxy.Reset();

        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        EventHandler<RobotStateUpdate> onStateUpdated = (_, update) => ApplyUpdate(update, useProxies, progress);
        executor.StateUpdated += onStateUpdated;

        try
        {
            await RunScriptAsync(code, useProxies, linkedCancellation, progress);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Отмену запросил UI: это прерывание запуска, а не ошибка в коде пользователя.
        }
        finally
        {
            executor.StateUpdated -= onStateUpdated;
            State.PropertyChanged -= OnStatePropertyChanged;

            if (useProxies)
                editorProxy.SetCurrentExecutionLine(0);

            State.IsRunning = false;
        }

        progress.Interrupted = cancellationToken.IsCancellationRequested;

        var result = CreateResult(progress);

        logger.LogInformation(
            "Игра завершена: победа = {Win}, строк = {Lines}, закрашено = {Drew}, пройдено = {Walked}",
            result.Win,
            result.TotalLines,
            result.PointsDrew,
            result.PointsWalked);

        return result;
    }

    private async Task RunScriptAsync(
        string code,
        bool useProxies,
        CancellationTokenSource cancellation,
        RobotGameRunProgress progress)
    {
        await languageRunner.CompileAsync(code, cancellation.Token);

        await foreach (var line in languageRunner.ExecuteAsync(cancellation.Token))
        {
            if (line.CodeError.CodeErrorType != CodeErrorType.None)
                progress.Error ??= line.CodeError;

            if (line.LineNumber > 0)
            {
                progress.TotalLines++;

                if (useProxies)
                    editorProxy.SetCurrentExecutionLine(line.LineNumber);
            }

            if (progress.DeadType is null)
                continue;

            // Робот погиб: останавливаем скрипт так же, как это делала бы остановка из UI.
            await cancellation.CancelAsync();
            return;
        }
    }

    // Действия робота приходят из исполнителя прямо во время выполнения строки,
    // поэтому применяются к карте и счётчикам сразу, без накопления.
    private void ApplyUpdate(RobotStateUpdate update, bool useProxies, RobotGameRunProgress progress)
    {
        if (update.Actions is null || progress.DeadType is not null)
            return;

        foreach (var action in update.Actions)
        {
            Accumulate(action, progress);

            if (useProxies)
                ApplyAction(action);

            // После смерти робота остальные действия из пачки уже не выполнялись.
            if (progress.DeadType is not null)
                return;
        }
    }

    private void ApplyAction(RobotAction action)
    {
        if (action.DeadType is { } deadType)
        {
            mapProxy.KillRobot(action.Position.X, action.Position.Y, action.Direction, deadType);
            return;
        }

        if (action.Direction is { } direction)
            mapProxy.SetRobotPosition(action.Position.X, action.Position.Y, direction);

        if (action.CollectedCoin is { } coin)
            mapProxy.CollectCoin(coin.X, coin.Y);

        if (action.DrawnPoint is { } drawnPoint)
            mapProxy.MarkDrawn(drawnPoint.X, drawnPoint.Y);
    }

    private static void Accumulate(RobotAction action, RobotGameRunProgress progress)
    {
        if (action.Direction is not null && action.DeadType is null)
            progress.PointsWalked++;

        if (action.DrawnPoint is not null)
            progress.PointsDrew++;

        if (action.CollectedCoin is not null)
            progress.CoinsCollected++;

        if (action.DeadType is { } deadType)
            progress.DeadType = deadType;
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RobotGameState.Speed))
            languageRunner.Speed = State.Speed;
    }

    private RobotGameResult CreateResult(RobotGameRunProgress progress)
    {
        var map = State.Map;
        var mapState = executor.State;

        var coinsTotal = map?.Points.Count(point => point.HasCoin) ?? 0;
        var allCoinsCollected = map?.Points
            .Where(point => point.HasCoin)
            .All(point => mapState.IsCoinCollected(new Point(point.X, point.Y))) ?? true;

        var allRequiredDrawn = map?.Points
            .Where(point => point.RequireDraw)
            .All(point => mapState.IsDrawn(new Point(point.X, point.Y))) ?? true;

        var goal = map?.Points.FirstOrDefault(point => point.IsGoal);
        var onGoal = goal is null || (goal.X == mapState.Position.X && goal.Y == mapState.Position.Y);

        var win = progress.DeadType is null && progress.Error is null && !progress.Interrupted
            && allCoinsCollected && allRequiredDrawn && onGoal;

        return new RobotGameResult(
            win,
            progress.Interrupted,
            progress.TotalLines,
            progress.PointsDrew,
            progress.PointsWalked,
            progress.CoinsCollected,
            coinsTotal,
            progress.DeadType,
            progress.Error);
    }
}

// Накопители одного запуска: раннер отдаёт только строки, всё остальное считает движок.
internal sealed class RobotGameRunProgress
{
    public ulong TotalLines { get; set; }
    public ulong PointsDrew { get; set; }
    public ulong PointsWalked { get; set; }
    public int CoinsCollected { get; set; }
    public RobotDeadType? DeadType { get; set; }
    public CodeError? Error { get; set; }
    public bool Interrupted { get; set; }
}