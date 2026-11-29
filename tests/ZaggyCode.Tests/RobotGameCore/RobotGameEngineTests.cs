using System.Collections.ObjectModel;
using ZaggyCode.Core.Proxies.Interfaces;
using ZaggyCode.Modules.RobotGameCore;

namespace ZaggyCode.Tests.RobotGameCore;

public class RobotGameEngineTests
{
    [Fact]
    public async Task ExecuteAsync_WhenRobotWalksToGoalAndCollectsCoin_ReturnsWin()
    {
        // Arrange
        var map = CreateMap(width: 2, height: 1, spawnX: 0, spawnY: 0);
        GetPoint(map, 1, 0).HasCoin = true;
        GetPoint(map, 1, 0).IsGoal = true;

        var executor = new RobotExecutor(map);
        var controller = new RobotController { Executor = executor };
        var runner = new ScriptedLanguageRunner([controller.MoveRight]);
        var mapProxy = A.Fake<IRobotGameMapProxy>();
        var editorProxy = A.Fake<IRobotGameEditorProxy>();
        var systemUnderTests = CreateEngine(map, executor, runner, mapProxy, editorProxy);

        // Act
        var result = await systemUnderTests.ExecuteAsync("RobotController.MoveRight();");

        // Assert
        result.Win.Should().BeTrue();
        result.DeadType.Should().BeNull();
        result.Error.Should().BeNull();
        result.TotalLines.Should().Be(1);
        result.PointsWalked.Should().Be(1);
        result.PointsDrew.Should().Be(0);
        result.CoinsCollected.Should().Be(1);
        result.CoinsTotal.Should().Be(1);

        A.CallTo(() => mapProxy.SetRobotPosition(1, 0, RobotDirection.Right)).MustHaveHappened();
        A.CallTo(() => mapProxy.CollectCoin(1, 0)).MustHaveHappened();
        A.CallTo(() => editorProxy.SetCurrentExecutionLine(1)).MustHaveHappened();
        A.CallTo(() => editorProxy.SetCurrentExecutionLine(0)).MustHaveHappened();
    }

    [Fact]
    public async Task ExecuteAsync_WhenRobotFillsRequiredCell_CountsDrawnPointAndReturnsWin()
    {
        // Arrange
        var map = CreateMap(width: 1, height: 1, spawnX: 0, spawnY: 0);
        GetPoint(map, 0, 0).RequireDraw = true;
        GetPoint(map, 0, 0).IsGoal = true;

        var executor = new RobotExecutor(map);
        var controller = new RobotController { Executor = executor };
        var runner = new ScriptedLanguageRunner([controller.FillCell]);
        var mapProxy = A.Fake<IRobotGameMapProxy>();
        var systemUnderTests = CreateEngine(map, executor, runner, mapProxy, A.Fake<IRobotGameEditorProxy>());

        // Act
        var result = await systemUnderTests.ExecuteAsync("RobotController.FillCell();");

        // Assert
        result.Win.Should().BeTrue();
        result.PointsDrew.Should().Be(1);
        result.PointsWalked.Should().Be(0);

        A.CallTo(() => mapProxy.MarkDrawn(0, 0)).MustHaveHappened();
    }

    [Fact]
    public async Task ExecuteAsync_WhenRobotHitsWall_StopsRunWithWallDeath()
    {
        // Arrange
        var map = CreateMap(width: 2, height: 1, spawnX: 0, spawnY: 0);
        GetPoint(map, 1, 0).WallType = RobotWallType.Full;
        GetPoint(map, 1, 0).IsGoal = true;

        var executor = new RobotExecutor(map);
        var controller = new RobotController { Executor = executor };
        var runner = new ScriptedLanguageRunner([controller.MoveRight, controller.MoveRight]);
        var mapProxy = A.Fake<IRobotGameMapProxy>();
        var systemUnderTests = CreateEngine(map, executor, runner, mapProxy, A.Fake<IRobotGameEditorProxy>());

        // Act
        var result = await systemUnderTests.ExecuteAsync("RobotController.MoveRight();");

        // Assert
        result.Win.Should().BeFalse();
        result.DeadType.Should().Be(RobotDeadType.Wall);
        result.PointsWalked.Should().Be(0);
        executor.State.Position.Should().Be(new System.Drawing.Point(0, 0));

        A.CallTo(() => mapProxy.KillRobot(0, 0, RobotDirection.Right, RobotDeadType.Wall)).MustHaveHappened();
    }

    [Fact]
    public async Task ExecuteAsync_WithAnalyzeOnly_DoesNotTouchProxies()
    {
        // Arrange
        var map = CreateMap(width: 2, height: 1, spawnX: 0, spawnY: 0);
        GetPoint(map, 1, 0).IsGoal = true;

        var executor = new RobotExecutor(map);
        var controller = new RobotController { Executor = executor };
        var runner = new ScriptedLanguageRunner([controller.MoveRight]);
        var mapProxy = A.Fake<IRobotGameMapProxy>();
        var editorProxy = A.Fake<IRobotGameEditorProxy>();
        var systemUnderTests = CreateEngine(map, executor, runner, mapProxy, editorProxy);

        // Act
        var result = await systemUnderTests.ExecuteAsync(
            "RobotController.MoveRight();",
            executionType: ExecutionType.AnalyzeOnly);

        // Assert
        result.Win.Should().BeTrue();
        A.CallTo(mapProxy).MustNotHaveHappened();
        A.CallTo(editorProxy).MustNotHaveHappened();
    }

    private static RobotGameEngine CreateEngine(
        RobotMap map,
        IRobotExecutor executor,
        ILanguageRunner runner,
        IRobotGameMapProxy mapProxy,
        IRobotGameEditorProxy editorProxy)
    {
        var state = new RobotGameState
        {
            Speed = ExecutionSpeed.X20,
            Language = Language.CSharp,
            Map = map
        };

        var backgroundTaskHelper = A.Fake<IBackgroundTaskHelper>();
        A.CallTo(() => backgroundTaskHelper.StartBackground(A<BackgroundTaskStartDto>._))
            .Invokes((BackgroundTaskStartDto startDto) =>
                _ = startDto.DelegateToStart(new Progress<BackgroundProgressMove>()));

        return new RobotGameEngine(
            state,
            executor,
            runner,
            mapProxy,
            editorProxy,
            backgroundTaskHelper,
            A.Fake<ILogger<RobotGameEngine>>());
    }

    private static RobotMap CreateMap(int width, int height, int spawnX, int spawnY)
    {
        ObservableCollection<RobotGamePoint> points = [];

        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                points.Add(new RobotGamePoint { X = x, Y = y });

        GetPoint(points, spawnX, spawnY).IsSpawn = true;

        return new RobotMap
        {
            Width = width,
            Height = height,
            Points = points
        };
    }

    private static RobotGamePoint GetPoint(RobotMap map, int x, int y)
        => GetPoint(map.Points, x, y);

    private static RobotGamePoint GetPoint(IEnumerable<RobotGamePoint> points, int x, int y)
        => points.First(point => point.X == x && point.Y == y);
}