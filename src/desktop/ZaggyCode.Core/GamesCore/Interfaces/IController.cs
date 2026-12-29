using ZaggyCode.Core.GamesCore.Model;

namespace ZaggyCode.Core.GamesCore.Interfaces;

public interface IController
{
    public IReadOnlyCollection<ControllerModule> GenerateModules();
}