namespace ZaggyCode.Core.GamesCore.Model;

public sealed class ControllerModule
{
    public required string ModuleName { get; init; }
    public required IReadOnlyCollection<ModuleAction> Actions { get; init; }
}