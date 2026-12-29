namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

//#:NO_AI
public record class CSharpLanguageRunnerScriptGlobals(
    ScriptExecutionPacer Beholder,
    IRobotController Robot,
    TextWriter Output,
    TextReader Input
);
