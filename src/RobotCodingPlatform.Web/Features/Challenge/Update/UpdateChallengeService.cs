using FluentValidation;
using RobotCodingPlatform.Web.Features.Challenge.Create;

namespace RobotCodingPlatform.Web.Features.Challenge.Update;

public enum UpdateChallengeStatus
{
    Updated,
    ValidationFailed,
    NotFound
}

public record UpdateChallengeResult(
    UpdateChallengeStatus Status,
    ChallengeAdminDto? Challenge,
    IReadOnlyList<string> Errors);

public interface IUpdateChallengeService
{
    Task<UpdateChallengeResult> UpdateAsync(
        Guid id,
        CreateChallengeRequest request,
        CancellationToken ct = default);
}

public class UpdateChallengeService(
    IValidator<CreateChallengeRequest> validator,
    IChallengeRepository repository) : IUpdateChallengeService
{
    public async Task<UpdateChallengeResult> UpdateAsync(
        Guid id,
        CreateChallengeRequest request,
        CancellationToken ct = default)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return new UpdateChallengeResult(
                UpdateChallengeStatus.ValidationFailed,
                null,
                [.. validation.Errors.Select(e => e.ErrorMessage)]);
        }

        var challenge = await repository.GetTrackedByIdAsync(id, ct);
        if (challenge is null)
        {
            return new UpdateChallengeResult(
                UpdateChallengeStatus.NotFound,
                null,
                ["Испытание не найдено."]);
        }

        challenge.Name = request.Name.Trim();
        challenge.Description = request.Description.Trim();
        challenge.Width = request.Width;
        challenge.Height = request.Height;
        challenge.StartX = request.StartX;
        challenge.StartY = request.StartY;
        challenge.GoalX = request.GoalX;
        challenge.GoalY = request.GoalY;

        challenge.Obstacles.Clear();
        challenge.Obstacles.AddRange((request.Obstacles ?? [])
            .Select(o => new ChallengeObstacle { X = o.X, Y = o.Y }));

        challenge.HiddenMaps.Clear();
        challenge.HiddenMaps.AddRange((request.HiddenMaps ?? [])
            .Select((map, index) => new ChallengeHiddenMap
            {
                Id = Guid.NewGuid(),
                Name = map.Name.Trim(),
                Position = index,
                Width = map.Width,
                Height = map.Height,
                StartX = map.StartX,
                StartY = map.StartY,
                GoalX = map.GoalX,
                GoalY = map.GoalY,
                Obstacles = [.. (map.Obstacles ?? [])
                    .Select(o => new ChallengeHiddenMapObstacle { X = o.X, Y = o.Y })]
            }));

        await repository.SaveChangesAsync(ct);

        return new UpdateChallengeResult(
            UpdateChallengeStatus.Updated,
            challenge.ToAdminDto(),
            []);
    }
}
