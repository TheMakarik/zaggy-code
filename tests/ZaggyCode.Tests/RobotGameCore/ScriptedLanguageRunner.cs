using System.Runtime.CompilerServices;

namespace ZaggyCode.Tests.RobotGameCore;

// Раннер, который вместо скрипта выполняет заранее заданные строки: действие строки
// выполняется до выдачи трассы, как это делает настоящий раннер после паузы темпа.
public sealed class ScriptedLanguageRunner(IReadOnlyList<Action> lines) : ILanguageRunner
{
    public ExecutionSpeed Speed { get; set; } = ExecutionSpeed.X1;

    public void Configure(LanguageRunnerDto dto) => Speed = dto.Speed;

    public Task CompileAsync(string code, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public async IAsyncEnumerable<LineTrace> ExecuteAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lines[index]();
            await Task.Yield();

            yield return new LineTrace(index + 1, 1);
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}