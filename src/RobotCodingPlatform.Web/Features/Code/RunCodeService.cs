using MassTransit;
using RobotCodingPlatform.Core.Contracts;
using RobotCodingPlatform.Web.Features.Challenge;

namespace RobotCodingPlatform.Web.Features.Code;

public interface IRunCodeService
{
    public Task<RunCodeResult> Run(RunCodeParams parameters, CancellationToken cancellationToken);

    public Task<RunCodeResult?> RunChallenge(Guid challengeId, string code, CancellationToken cancellationToken);
}

public class RunCodeService(
    IRequestClient<RunScriptCommand> client,
    IChallengeRepository challengeRepository
) : IRunCodeService
{
    private const int MaxCodeLength = 20_000;

    public async Task<RunCodeResult> Run(RunCodeParams parameters, CancellationToken cancellationToken)
    {
        if (parameters.Goal is null || parameters.Start is null || parameters.Obstacles is null)
        {
            return RunCodeResult.InvalidMap("Не заданы старт, цель или препятствия.");
        }

        var validationError = ValidateCode(parameters.Code);
        if (validationError is not null)
        {
            return validationError;
        }

        var command = new RunScriptCommand(
                Code: parameters.Code,
                Width: parameters.Width,
                Height: parameters.Height,
                Goal: new MapPoint(parameters.Goal.X, parameters.Goal.Y),
                Obstacles: [.. parameters.Obstacles.Select(o => new MapPoint(o.X, o.Y))],
                StartX: parameters.Start.X,
                StartY: parameters.Start.Y
            );

        return await ExecuteCommand(command, cancellationToken);
    }

    public async Task<RunCodeResult?> RunChallenge(
        Guid challengeId,
        string code,
        CancellationToken cancellationToken)
    {
        var challenge = await challengeRepository.GetByIdAsync(challengeId, cancellationToken);
        if (challenge is null)
        {
            return null;
        }

        var validationError = ValidateCode(code);
        if (validationError is not null)
        {
            return validationError;
        }

        var command = new RunScriptCommand(
            Code: code,
            Width: challenge.Width,
            Height: challenge.Height,
            Goal: new MapPoint(challenge.GoalX, challenge.GoalY),
            Obstacles: [.. challenge.Obstacles.Select(o => new MapPoint(o.X, o.Y))],
            StartX: challenge.StartX,
            StartY: challenge.StartY,
            HiddenMaps: [.. challenge.HiddenMaps
                .OrderBy(h => h.Position)
                .Select(h => new HiddenMapDefinition(
                    h.Name,
                    h.Width,
                    h.Height,
                    new MapPoint(h.GoalX, h.GoalY),
                    [.. h.Obstacles.Select(o => new MapPoint(o.X, o.Y))],
                    h.StartX,
                    h.StartY))]);

        return await ExecuteCommand(command, cancellationToken);
    }

    private static RunCodeResult? ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return RunCodeResult.CompilationError("Код не может быть пустым.");
        }

        if (code.Length > MaxCodeLength)
        {
            return RunCodeResult.CompilationError(
                $"Код не должен превышать {MaxCodeLength} символов.");
        }

        return null;
    }

    private async Task<RunCodeResult> ExecuteCommand(
        RunScriptCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetResponse<RunScriptResult>(
                command, cancellationToken, RequestTimeout.After(s: 10));

            return new RunCodeResult
            {
                Success = response.Message.Success,
                Message = response.Message.Error ?? "",
                Compiled = response.Message.Compiled,
                ErrorKind = response.Message.ErrorKind,
                Iterations = response.Message.Iterations
            };
        }
        catch (RequestTimeoutException)
        {
            return RunCodeResult.Timeout("Выполнение скрипта истекло по таймауту.");
        }
        catch (RequestFaultException ex)
        {
            return RunCodeResult.WorkerError($"Ошибка Worker: {ex.Message}");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return RunCodeResult.WorkerError($"Ошибка Worker: {ex.Message}");
        }
    }
}
