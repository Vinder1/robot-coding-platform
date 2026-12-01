using RobotCodingPlatform.Web.Features.Challenge;
using RobotCodingPlatform.Web.Features.Challenge.Create;
using RobotCodingPlatform.Web.Features.Challenge.Update;

namespace RobotCodingPlatform.Tests;

public class UpdateChallengeTests
{
    [Fact]
    public async Task UpdateAsync_ReplacesMapsAndOrdersHiddenMaps()
    {
        var existing = CreateChallenge();
        var repository = new FakeChallengeRepository(existing);
        var service = new UpdateChallengeService(new CreateChallengeRequestValidator(), repository);

        var request = new CreateChallengeRequest
        {
            Name = "  Обновлённое испытание  ",
            Description = "  Новое описание  ",
            Width = 6,
            Height = 5,
            StartX = 0,
            StartY = 0,
            GoalX = 5,
            GoalY = 4,
            Obstacles = [new() { X = 2, Y = 2 }],
            HiddenMaps =
            [
                new()
                {
                    Name = "  Первая скрытая  ",
                    Width = 4,
                    Height = 3,
                    StartX = 0,
                    StartY = 0,
                    GoalX = 3,
                    GoalY = 2,
                    Obstacles = [new() { X = 1, Y = 1 }]
                },
                new()
                {
                    Name = "Вторая скрытая",
                    Width = 3,
                    Height = 3,
                    StartX = 0,
                    StartY = 0,
                    GoalX = 2,
                    GoalY = 2,
                    Obstacles = []
                }
            ]
        };

        var result = await service.UpdateAsync(existing.Id, request);

        Assert.Equal(UpdateChallengeStatus.Updated, result.Status);
        Assert.Empty(result.Errors);
        Assert.NotNull(result.Challenge);
        Assert.Equal("Обновлённое испытание", result.Challenge.Name);
        Assert.Equal("Новое описание", result.Challenge.Description);
        Assert.Equal(6, result.Challenge.Width);
        Assert.Equal(5, result.Challenge.Height);
        Assert.Equal(5, result.Challenge.GoalX);
        Assert.Equal(4, result.Challenge.GoalY);
        Assert.Single(result.Challenge.Obstacles);
        Assert.Equal(2, result.Challenge.Obstacles[0].X);
        Assert.Equal(2, result.Challenge.Obstacles[0].Y);

        Assert.Collection(
            result.Challenge.HiddenMaps,
            first =>
            {
                Assert.Equal("Первая скрытая", first.Name);
                Assert.Equal(0, first.Position);
                Assert.Single(first.Obstacles);
            },
            second =>
            {
                Assert.Equal("Вторая скрытая", second.Name);
                Assert.Equal(1, second.Position);
                Assert.Empty(second.Obstacles);
            });

        Assert.Equal(1, repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ChallengeMissing_ReturnsNotFound()
    {
        var repository = new FakeChallengeRepository(null);
        var service = new UpdateChallengeService(new CreateChallengeRequestValidator(), repository);

        var result = await service.UpdateAsync(Guid.NewGuid(), ValidRequest());

        Assert.Equal(UpdateChallengeStatus.NotFound, result.Status);
        Assert.Null(result.Challenge);
        Assert.Equal(0, repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_InvalidRequest_ReturnsValidationErrorsWithoutSaving()
    {
        var existing = CreateChallenge();
        var repository = new FakeChallengeRepository(existing);
        var service = new UpdateChallengeService(new CreateChallengeRequestValidator(), repository);

        var request = new CreateChallengeRequest
        {
            Name = string.Empty,
            Description = "Описание",
            Width = 3,
            Height = 3,
            StartX = 0,
            StartY = 0,
            GoalX = 2,
            GoalY = 2,
            Obstacles = [],
            HiddenMaps = []
        };

        var result = await service.UpdateAsync(existing.Id, request);

        Assert.Equal(UpdateChallengeStatus.ValidationFailed, result.Status);
        Assert.Null(result.Challenge);
        Assert.Contains(result.Errors, error => error.Contains("Название"));
        Assert.Equal("Исходное испытание", existing.Name);
        Assert.Equal(0, repository.SaveChangesCount);
    }

    private static CreateChallengeRequest ValidRequest() => new()
    {
        Name = "Испытание",
        Description = "Описание",
        Width = 3,
        Height = 3,
        StartX = 0,
        StartY = 0,
        GoalX = 2,
        GoalY = 2,
        Obstacles = [],
        HiddenMaps = []
    };

    private static Challenge CreateChallenge() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Исходное испытание",
        Description = "Исходное описание",
        Width = 3,
        Height = 3,
        StartX = 0,
        StartY = 0,
        GoalX = 2,
        GoalY = 2,
        Obstacles = [new ChallengeObstacle { X = 1, Y = 1 }],
        HiddenMaps =
        [
            new ChallengeHiddenMap
            {
                Id = Guid.NewGuid(),
                Name = "Старая скрытая",
                Position = 0,
                Width = 3,
                Height = 3,
                StartX = 0,
                StartY = 0,
                GoalX = 2,
                GoalY = 2,
                Obstacles = [new ChallengeHiddenMapObstacle { X = 0, Y = 1 }]
            }
        ]
    };

    private sealed class FakeChallengeRepository(Challenge? challenge) : IChallengeRepository
    {
        private Challenge? _challenge = challenge;

        public int SaveChangesCount { get; private set; }

        public Task<Challenge> CreateAsync(Challenge item, CancellationToken ct = default)
        {
            _challenge = item;
            return Task.FromResult(item);
        }

        public Task<IReadOnlyList<Challenge>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Challenge>>(_challenge is null ? [] : [_challenge]);

        public Task<Challenge?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_challenge);

        public Task<Challenge?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_challenge);

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }
    }
}
