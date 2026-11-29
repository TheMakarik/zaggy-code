namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

//#:NO_AI
[Language(Language.CSharp), LanguagePrettyName("C#")]
public sealed partial class CSharpLanguageRunner(
    ILogger<CSharpLanguageRunner> logger,
    ISettingsStorage<CSharpSettings> settings,
    IOptions<SpeedMillisecondsOptions> millisecondsOptions) : LanguageRunnerBase
{
    private const string InitialCode = "Console.SetIn(Input);\r\nConsole.SetOut(Output);\r\n";
    private const int ScriptStopTimeoutMilliseconds = 1000;
    private const int ScriptPollMilliseconds = 10;
    
    private static readonly string[] defaultImports = new[]
    {
        "System",
        "System.Collections.Generic",
        "System.Linq",
        "System.Text",
        "System.Threading.Tasks",
        "ZaggyCode.Modules.LanguageRuntime.CSharp"
    };

    private static readonly Assembly[] defaultReferences = new[]
    {
        typeof(object).Assembly,
        typeof(Console).Assembly,
        typeof(CSharpLanguageRunner).Assembly,
        typeof(IRobotExecutor).Assembly,
        typeof(Task).Assembly
    };

    private static readonly ScriptOptions scriptOptions = ScriptOptions.Default
        .WithReferences(defaultReferences)
        .WithImports(defaultImports);

    private readonly ILogger<CSharpLanguageRunner> m_logger = logger;
    private readonly ISettingsStorage<CSharpSettings> m_settings = settings;
    private readonly IOptions<SpeedMillisecondsOptions> m_millisecondsOptions = millisecondsOptions;

    private Script<object>? _script;
    private IReadOnlyList<int> _statementLines = [];

    public override async Task CompileAsync(string code, CancellationToken cancellationToken = default)
    {
        _script = null;
        _statementLines = [];

        try
        {
            _script = CSharpScript
                .Create(InitialCode, scriptOptions, typeof(CSharpLanguageRunnerScriptGlobals))
                .ContinueWith(ApplyBeholder(code));

            ImmutableArray<Diagnostic> diagnostics = _script.Compile(cancellationToken);
            if (diagnostics.Any())
                throw new CompilationErrorException("Ошибка компиляции кода C#", diagnostics);
        }
        catch (CompilationErrorException ex)
        {
            string errors = string.Join(
                Environment.NewLine,
                ex.Diagnostics.Select(d => d.GetMessage()));

            m_logger.LogError("Ошибка компиляции кода C#: {errors}", errors);
            await Output.WriteLineAsync(errors);
        }
        catch (TaskCanceledException)
        {
            _ = 0xDEAD + 0xBEEF;
        }
        catch (Exception ex)
        {
            _ = 0xBAD + 0xC0DE;
            m_logger.LogError(ex, "Необработанное исключение при выполнении кода.");
        }
    }

    public override async IAsyncEnumerable<LineTrace> ExecuteAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_script is null)
            yield break;

        using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, cancellationToken);
        cancellationToken = cts.Token;

        SemaphoreSlim beholder = new SemaphoreSlim(0, 1);
        CSharpLanguageRunnerScriptGlobals globals = new CSharpLanguageRunnerScriptGlobals(beholder, RobotController, Output, Input);
        Script<object> script = _script;
        IReadOnlyList<int> statementLines = _statementLines;

        // RunAsync исполняет скрипт на вызывающем потоке и сразу блокируется на первом eholder.Wait()
        TaskCompletionSource<ScriptState<object>> stateCompletion =
            new TaskCompletionSource<ScriptState<object>>(TaskCreationOptions.RunContinuationsAsynchronously);

        Thread scriptThread = new Thread(() => RunScript(script, globals, cancellationToken, stateCompletion))
        {
            IsBackground = true,
            Name = "ZaggyCode C# execution"
        };

        scriptThread.Start();
        Task<ScriptState<object>> stateTask = stateCompletion.Task;

        int lineIndex = 0;
        int lineSpan = 1;

        try
        {
            while (!stateTask.IsCompleted && !stateTask.IsCanceled && lineIndex < statementLines.Count)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (beholder.CurrentCount > 0)
                {
                    await Task.Delay(ScriptPollMilliseconds, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                // Трасса отдаётся до Release, чтобы подсветка строки появлялась одновременно с действием робота, а не после него.
                yield return new LineTrace(statementLines[lineIndex], lineSpan, new CodeError(CodeErrorType.None));
                lineIndex += 1;

                beholder.Release();

                // Скорость меняется на ходу, поэтому берём её перед каждым шагом.
                await Task.Delay(Speed.GetActual(m_millisecondsOptions.Value), cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            StopScript(scriptThread, stateTask, cancellationToken);
            if (stateTask.IsCompleted)
                await ReportExecutionResultAsync(stateTask).ConfigureAwait(false);
        }
    }

    private void RunScript(
        Script<object> script,
        CSharpLanguageRunnerScriptGlobals globals,
        CancellationToken cancellationToken,
        TaskCompletionSource<ScriptState<object>> completion)
    {
        try
        {
            completion.TrySetResult(script.RunAsync(globals, cancellationToken).GetAwaiter().GetResult());
        }
        catch (OperationCanceledException)
        {
            completion.TrySetCanceled();
        }
        catch (ThreadInterruptedException)
        {
            completion.TrySetCanceled();
        }
        catch (Exception exception)
        {
            completion.TrySetException(exception);
        }
    }

    // Барьер не умеет отменяться, поэтому при отмене будим поток скрипта
    private void StopScript(Thread scriptThread, Task stateTask, CancellationToken cancellationToken)
    {
        if (stateTask.IsCompleted)
            return;

        if (cancellationToken.IsCancellationRequested)
            scriptThread.Interrupt();

        if (!scriptThread.Join(ScriptStopTimeoutMilliseconds) && m_logger.IsEnabled(LogLevel.Warning))
            m_logger.LogWarning("Скрипт C# не остановился и оставлен выполняться");
    }

    private async Task ReportExecutionResultAsync(Task<ScriptState<object>> stateTask)
    {
        try
        {
            await stateTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Штатное завершение по отмене или сработавшему таймауту.
        }
        catch (CompilationErrorException ex)
        {
            string errors = string.Join(
                Environment.NewLine,
                ex.Diagnostics.Select(d => d.GetMessage()));

            m_logger.LogError("Ошибка компиляции кода C#: {errors}", errors);
            await Output.WriteLineAsync(errors);
        }
        catch (Exception ex)
        {
            m_logger.LogError(ex, "Необработанное исключение при выполнении кода.");
            await Output.WriteLineAsync(ex.Message);
        }
    }

    private string ApplyBeholder(string code)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(code);
        ImmutableArray<Diagnostic> diagnostics = tree.GetDiagnostics().ToImmutableArray();

        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
            throw new CompilationErrorException("Ошибка компиляции кода C#", diagnostics);
        
        LineSemaphoreRewriter rewriter = new LineSemaphoreRewriter(m_settings.Value, "Beholder");
        SyntaxNode root = tree.GetRoot();
        
        SyntaxNode modifiedRoot = rewriter.Visit(root);
        _statementLines = rewriter.StatementLines;
        string modifiedCode = modifiedRoot.ToFullString();

        return modifiedCode;
    }
}
