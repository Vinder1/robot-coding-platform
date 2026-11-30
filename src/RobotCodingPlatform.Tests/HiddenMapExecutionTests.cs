using RobotCodingPlatform.Core;

namespace RobotCodingPlatform.Tests;

public class HiddenMapExecutionTests
{
    [Fact]
    public void ExecuteMaps_MainAndHiddenMapsPassed_SumsIterations()
    {
        var maps = new List<ExecutionMap>
        {
            new(null, 1, 2, (0, 0), (0, 1)),
            new("Вторая карта", 1, 2, (0, 0), (0, 1))
        };

        var result = ScriptExecutor.ExecuteMaps("move 1", maps);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        Assert.Equal(ScriptExecutionErrorKind.None, result.ErrorKind);
        Assert.Equal(2, result.Iterations);
    }

    [Fact]
    public void ExecuteMaps_HiddenMapGoalNotReached_ReportsHiddenMapName()
    {
        var maps = new List<ExecutionMap>
        {
            new(null, 1, 2, (0, 0), (0, 1)),
            new("Ловушка", 3, 3, (0, 0), (2, 2))
        };

        var result = ScriptExecutor.ExecuteMaps("move 1", maps);

        Assert.False(result.Success);
        Assert.True(result.Compiled);
        Assert.Equal(ScriptExecutionErrorKind.HiddenMapFailed, result.ErrorKind);
        Assert.Contains("Ловушка", result.Error);
        Assert.Contains("скрытую карту", result.Error);
        Assert.Equal(2, result.Iterations);
    }

    [Fact]
    public void ExecuteMaps_MainMapGoalNotReached_DoesNotCheckHiddenMaps()
    {
        var maps = new List<ExecutionMap>
        {
            new(null, 3, 3, (0, 0), (2, 2)),
            new("Ловушка", 1, 2, (0, 0), (0, 1))
        };

        var result = ScriptExecutor.ExecuteMaps("move 1", maps);

        Assert.False(result.Success);
        Assert.Null(result.Error);
        Assert.Equal(ScriptExecutionErrorKind.None, result.ErrorKind);
        Assert.Equal(1, result.Iterations);
    }
}
