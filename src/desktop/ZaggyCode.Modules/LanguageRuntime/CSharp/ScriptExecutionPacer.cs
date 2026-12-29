namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

//#:NO_AI
public sealed class ScriptExecutionPacer(CancellationToken cancellationToken)
{
    private readonly SemaphoreSlim _lineArrived = new(0, 1);
    private readonly SemaphoreSlim _lineAllowed = new(0, 1);

    // Строка, к которой скрипт подошёл и на которой остановлен.
    public int CurrentLine
    {
        get;
        private set;
    }

    public void Wait(int line)
    {
        CurrentLine = line;
        _lineArrived.Release();
        _lineAllowed.Wait(cancellationToken);
    }

    // Движок: ждёт, пока скрипт подойдёт к очередной строке.
    public Task<bool> WaitForLineAsync(TimeSpan timeout)
        => _lineArrived.WaitAsync(timeout, cancellationToken);

    // Движок: разрешает выполнить сообщённую строку.
    public void Continue()
        => _lineAllowed.Release();
}