namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

//#:NO_AI
[Language(Language.CSharp), LanguagePrettyName("C#")]
public sealed partial class CSharpLanguageRunner(
    ILogger<CSharpLanguageRunner> logger,
    ISettingsStorage<CSharpSettings> settings,
    IOptions<SpeedMillisecondsOptions> millisecondsOptions) : LanguageRunnerBase
{
    private const string InitialCode = "Console.SetIn(Input);\r\nConsole.SetOut(Output);\r\n";
    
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

    public override async Task CompileAsync(string code, CancellationToken cancellationToken = default)
    {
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

        Task<ScriptState<object>> stateTask;
        SemaphoreSlim beholder = new SemaphoreSlim(0, 1);
        CSharpLanguageRunnerScriptGlobals globals = new CSharpLanguageRunnerScriptGlobals(beholder, RobotController, Output, Input);

        try
        {
            stateTask = _script.RunAsync(globals, cancellationToken);
        }
        catch (CompilationErrorException ex)
        {
            string errors = string.Join(
                Environment.NewLine,
                ex.Diagnostics.Select(d => d.GetMessage()));

            m_logger.LogError("Ошибка компиляции кода C#: {errors}", errors);
            Output.WriteLine(errors);
            yield break;
        }
        catch (TaskCanceledException)
        {
            _ = 0xDEAD + 0xBEEF;
            yield break;
        }

        int lineNumber = 0;
        int lineSpan = 1;

        while (!stateTask.IsCompleted && !stateTask.IsCanceled)
        {
            lineNumber += 1;
            beholder.Release();
            await Task.Delay(Speed.GetActual(m_millisecondsOptions.Value));

            yield return new LineTrace(lineNumber, lineSpan, new CodeError(CodeErrorType.None));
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
        string modifiedCode = modifiedRoot.ToFullString();

        return modifiedCode;
    }
}
