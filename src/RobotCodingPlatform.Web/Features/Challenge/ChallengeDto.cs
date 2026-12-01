namespace RobotCodingPlatform.Web.Features.Challenge;

public record ChallengeObstacleDto(int X, int Y);

public record ChallengeHiddenMapDto(
    Guid Id,
    string Name,
    int Position,
    int Width,
    int Height,
    int StartX,
    int StartY,
    int GoalX,
    int GoalY,
    IReadOnlyList<ChallengeObstacleDto> Obstacles);

public record ChallengeAdminDto(
    Guid Id,
    string Name,
    string Description,
    int Width,
    int Height,
    int StartX,
    int StartY,
    int GoalX,
    int GoalY,
    IReadOnlyList<ChallengeObstacleDto> Obstacles,
    IReadOnlyList<ChallengeHiddenMapDto> HiddenMaps,
    DateTime CreatedAt);

public record ChallengeDto(
    Guid Id,
    string Name,
    string Description,
    int Width,
    int Height,
    int StartX,
    int StartY,
    int GoalX,
    int GoalY,
    IReadOnlyList<ChallengeObstacleDto> Obstacles,
    int HiddenMapCount,
    DateTime CreatedAt);

public record ChallengeSummaryDto(
    Guid Id,
    string Name,
    int Width,
    int Height,
    int StartX,
    int StartY,
    int GoalX,
    int GoalY,
    int ObstacleCount,
    int HiddenMapCount,
    DateTime CreatedAt);

public static class ChallengeMappings
{
    public static ChallengeAdminDto ToAdminDto(this Challenge challenge) => new(
        challenge.Id,
        challenge.Name,
        challenge.Description,
        challenge.Width,
        challenge.Height,
        challenge.StartX,
        challenge.StartY,
        challenge.GoalX,
        challenge.GoalY,
        [.. challenge.Obstacles.Select(o => new ChallengeObstacleDto(o.X, o.Y))],
        [.. challenge.HiddenMaps
            .OrderBy(h => h.Position)
            .Select(h => new ChallengeHiddenMapDto(
                h.Id,
                h.Name,
                h.Position,
                h.Width,
                h.Height,
                h.StartX,
                h.StartY,
                h.GoalX,
                h.GoalY,
                [.. h.Obstacles.Select(o => new ChallengeObstacleDto(o.X, o.Y))]))],
        challenge.CreatedAt);

    public static ChallengeDto ToDto(this Challenge challenge) => new(
        challenge.Id,
        challenge.Name,
        challenge.Description,
        challenge.Width,
        challenge.Height,
        challenge.StartX,
        challenge.StartY,
        challenge.GoalX,
        challenge.GoalY,
        [.. challenge.Obstacles.Select(o => new ChallengeObstacleDto(o.X, o.Y))],
        challenge.HiddenMaps.Count,
        challenge.CreatedAt);

    public static ChallengeSummaryDto ToSummaryDto(this Challenge challenge) => new(
        challenge.Id,
        challenge.Name,
        challenge.Width,
        challenge.Height,
        challenge.StartX,
        challenge.StartY,
        challenge.GoalX,
        challenge.GoalY,
        challenge.Obstacles.Count,
        challenge.HiddenMaps.Count,
        challenge.CreatedAt);
}
