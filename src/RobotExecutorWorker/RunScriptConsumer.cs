using MassTransit;
using RobotCodingPlatform.Core;
using RobotCodingPlatform.Core.Contracts;

namespace RobotExecutorWorker;

public class RunScriptConsumer(
    ILogger<RunScriptConsumer> logger,
    ExecutionLimits limits) : IConsumer<RunScriptCommand>
{
    public async Task Consume(ConsumeContext<RunScriptCommand> context)
    {
        var message = context.Message;

        var maps = new List<ExecutionMap>
        {
            new(
                null,
                message.Width,
                message.Height,
                (message.StartX, message.StartY),
                (message.Goal.X, message.Goal.Y),
                (message.Obstacles ?? []).Select(o => (o.X, o.Y)).ToList())
        };

        foreach (var hidden in message.HiddenMaps ?? [])
        {
            maps.Add(new ExecutionMap(
                hidden.Name,
                hidden.Width,
                hidden.Height,
                (hidden.StartX, hidden.StartY),
                (hidden.Goal.X, hidden.Goal.Y),
                (hidden.Obstacles ?? []).Select(o => (o.X, o.Y)).ToList()));
        }

        var result = ScriptExecutor.ExecuteMaps(message.Code, maps, limits);

        if (result.Error is not null)
        {
            logger.LogWarning(
                "Script execution finished with {Kind}: {Error}",
                result.ErrorKind,
                result.Error);
        }

        await context.RespondAsync(new RunScriptResult(
            result.Success,
            result.Error,
            result.Compiled,
            result.ErrorKind.ToString(),
            result.Iterations));
    }
}
