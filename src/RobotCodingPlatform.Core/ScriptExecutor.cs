namespace RobotCodingPlatform.Core;

public enum ScriptExecutionErrorKind
{
    None,
    Compilation,
    InvalidMap,
    Runtime,
    LimitExceeded,
    HiddenMapFailed
}

public record ScriptExecutionResult(
    bool Success,
    string? Error = null,
    ScriptExecutionErrorKind ErrorKind = ScriptExecutionErrorKind.None,
    int Iterations = 0)
{
    /// <summary>
    /// <c>false</c> только при ошибке лексера/парсера. Ошибки карты и рантайма
    /// означают, что код был успешно разобран.
    /// </summary>
    public bool Compiled => ErrorKind != ScriptExecutionErrorKind.Compilation;
}

public sealed record ExecutionMap(
    string? Name,
    int Width,
    int Height,
    (int X, int Y) Start,
    (int X, int Y) Goal,
    IReadOnlyList<(int X, int Y)>? Obstacles = null);

/// <summary>
/// Общий запуск программы робота: лексер → парсер → карта → робот → интерпретатор.
/// Используется и синхронной проверкой, и асинхронной попыткой решения.
/// </summary>
public static class ScriptExecutor
{
    public static ScriptExecutionResult Execute(
        string code,
        int width,
        int height,
        (int X, int Y) goal,
        IEnumerable<(int X, int Y)>? obstacles,
        int startX,
        int startY,
        ExecutionLimits? limits = null)
    {
        return ExecuteMaps(
            code,
            [new ExecutionMap(null, width, height, (startX, startY), goal, obstacles?.ToList())],
            limits);
    }

    /// <summary>
    /// Выполняет код последовательно на всех картах. Первая карта считается основной,
    /// остальные — скрытыми. Если код не прошёл скрытую карту, ошибка содержит её имя.
    /// </summary>
    public static ScriptExecutionResult ExecuteMaps(
        string code,
        IReadOnlyList<ExecutionMap> maps,
        ExecutionLimits? limits = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new ScriptExecutionResult(
                false,
                "Code cannot be empty.",
                ScriptExecutionErrorKind.Compilation);
        }

        if (maps is null || maps.Count == 0)
        {
            return new ScriptExecutionResult(
                false,
                "No maps to execute.",
                ScriptExecutionErrorKind.InvalidMap);
        }

        List<Node> astNodes;

        try
        {
            var tokens = Lexer.Tokenize(code);
            astNodes = Parser.Parse(tokens);
        }
        catch (SyntaxError ex)
        {
            return new ScriptExecutionResult(
                false,
                ex.Message,
                ScriptExecutionErrorKind.Compilation);
        }
        catch (Exception ex)
        {
            return new ScriptExecutionResult(
                false,
                ex.Message,
                ScriptExecutionErrorKind.Compilation);
        }

        var totalIterations = 0;

        for (var index = 0; index < maps.Count; index++)
        {
            var map = maps[index];
            var result = ExecuteOnMap(astNodes, map, limits);
            totalIterations += result.Iterations;

            if (result.Success)
            {
                continue;
            }


            if (index == 0)
            {
                return result with { Iterations = totalIterations };
            }

            var hiddenMapName = string.IsNullOrWhiteSpace(map.Name)
                ? $"№{index}"
                : $"«{map.Name}»";
            var reason = result.Error ?? "цель не достигнута.";

            return new ScriptExecutionResult(
                false,
                $"Код не прошёл скрытую карту {hiddenMapName}: {reason}",
                ScriptExecutionErrorKind.HiddenMapFailed,
                totalIterations);
        }

        return new ScriptExecutionResult(
            true,
            null,
            ScriptExecutionErrorKind.None,
            totalIterations);
    }

    private static ScriptExecutionResult ExecuteOnMap(
        List<Node> astNodes,
        ExecutionMap mapDefinition,
        ExecutionLimits? limits)
    {
        var obstacles = mapDefinition.Obstacles?.ToList() ?? [];
        var mapError = MapValidation.Validate(
            mapDefinition.Width,
            mapDefinition.Height,
            mapDefinition.Start,
            mapDefinition.Goal,
            obstacles);

        if (mapError is not null)
        {
            return new ScriptExecutionResult(
                false,
                mapError,
                ScriptExecutionErrorKind.InvalidMap);
        }

        var map = new GameMap(mapDefinition.Width, mapDefinition.Height, mapDefinition.Goal, obstacles);
        var robot = new Robot(map, mapDefinition.Start.X, mapDefinition.Start.Y, limits);
        var interpreter = new Interpreter(robot, limits);

        try
        {
            interpreter.Interpret(astNodes);

            return new ScriptExecutionResult(
                robot.IsGoalReached,
                null,
                ScriptExecutionErrorKind.None,
                interpreter.Iterations);
        }
        catch (ExecutionLimitExceededException ex)
        {
            return new ScriptExecutionResult(
                false,
                ex.Message,
                ScriptExecutionErrorKind.LimitExceeded,
                interpreter.Iterations);
        }
        catch (Exception ex)
        {
            return new ScriptExecutionResult(
                false,
                ex.Message,
                ScriptExecutionErrorKind.Runtime,
                interpreter.Iterations);
        }
    }
}
