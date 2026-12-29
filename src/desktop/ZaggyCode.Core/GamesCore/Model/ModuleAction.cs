namespace ZaggyCode.Core.GamesCore.Model;

public sealed class ModuleAction
{
    public required string Name { get; init; }
    public required Action Action { get; init; }
}