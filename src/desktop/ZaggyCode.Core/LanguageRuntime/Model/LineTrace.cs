namespace ZaggyCode.Core.LanguageRuntime.Model;

public readonly struct LineTrace(int lineNumber, int lineSpan, CodeError codeError = default)
{
    public int LineNumber { get; } = lineNumber;
    public int LineSpan { get; } = lineSpan;
    public CodeError CodeError { get; } = codeError;
}