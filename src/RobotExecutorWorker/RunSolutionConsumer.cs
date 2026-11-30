using MassTransit;
using RobotCodingPlatform.Core;
using RobotCodingPlatform.Core.Contracts;

namespace RobotExecutorWorker;

public class RunSolutionConsumer(
    ILogger<RunSolutionConsumer> logger,
    ExecutionLimits limits) : IConsumer<RunSolutionCommand>
{
    public async Task Consume(ConsumeContext<RunSolutionCommand> context)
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
                "Solution attempt {AttemptId} finished with {Kind}: {Error}",
                message.AttemptId,
                result.ErrorKind,
                result.Error);
        }

        await context.Publish(new SolutionAttemptCompleted(
            message.AttemptId,
            result.Success,
            result.Error,
            DateTime.UtcNow,
            result.Iterations));
    }
}
