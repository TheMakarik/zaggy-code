namespace ZaggyCode.Core.LanguageRuntime.Interfaces;

public interface ILanguageRunner : IAsyncDisposable
{
    ExecutionSpeed Speed { get; set; }
    void Configure(LanguageRunnerDto dto);
    Task CompileAsync(string code, CancellationToken cancellationToken = default);
    IAsyncEnumerable<LineTrace> ExecuteAsync(CancellationToken cancellationToken = default);
}
