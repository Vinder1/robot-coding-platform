using RobotCodingPlatform.Web.Features.Challenge;
using RobotCodingPlatform.Web.Features.Challenge.Create;

namespace RobotCodingPlatform.Web.Tests;

public class CreateChallengeServiceTests
{
    [Test]
    public async Task CreateAsync_ValidRequest_TrimsTextAndCreatesHiddenMapsInOrder()
    {
        var repository = new FakeChallengeRepository();
        var service = new CreateChallengeService(new CreateChallengeRequestValidator(), repository);

        var request = new CreateChallengeRequest
        {
            Name = "  Лабиринт  ",
            Description = "  Пройди лабиринт  ",
            Width = 5,
            Height = 4,
            StartX = 0,
            StartY = 0,
            GoalX = 4,
            GoalY = 3,
            Obstacles = [new() { X = 2, Y = 2 }],
            HiddenMaps =
            [
                new()
                {
                    Name = "  Первая  ",
                    Width = 3,
                    Height = 3,
                    StartX = 0,
                    StartY = 0,
                    GoalX = 2,
                    GoalY = 2,
                    Obstacles = [new() { X = 1, Y = 1 }]
                },
                new()
                {
                    Name = "  Вторая  ",
                    Width = 2,
                    Height = 2,
                    StartX = 0,
                    StartY = 0,
                    GoalX = 1,
                    GoalY = 1,
                    Obstacles = []
                }
            ]
        };

        var result = await service.CreateAsync(request);

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(result.Challenge).IsNotNull();
        await Assert.That(result.Challenge!.Name).IsEqualTo("Лабиринт");
        await Assert.That(result.Challenge.Description).IsEqualTo("Пройди лабиринт");
        await Assert.That(result.Challenge.Width).IsEqualTo(5);
        await Assert.That(result.Challenge.Height).IsEqualTo(4);
        await Assert.That(result.Challenge.Obstacles.Count).IsEqualTo(1);
        await Assert.That(result.Challenge.Obstacles[0].X).IsEqualTo(2);
        await Assert.That(result.Challenge.Obstacles[0].Y).IsEqualTo(2);
        await Assert.That(result.Challenge.HiddenMapCount).IsEqualTo(2);

        await Assert.That(repository.Created).IsNotNull();
        await Assert.That(repository.Created!.Name).IsEqualTo("Лабиринт");
        await Assert.That(repository.Created.HiddenMaps.Count).IsEqualTo(2);
        await Assert.That(repository.Created.HiddenMaps[0].Name).IsEqualTo("Первая");
        await Assert.That(repository.Created.HiddenMaps[0].Position).IsEqualTo(0);
        await Assert.That(repository.Created.HiddenMaps[1].Name).IsEqualTo("Вторая");
        await Assert.That(repository.Created.HiddenMaps[1].Position).IsEqualTo(1);
    }

    [Test]
    public async Task CreateAsync_InvalidRequest_ReturnsErrorsAndDoesNotCreateChallenge()
    {
        var repository = new FakeChallengeRepository();
        var service = new CreateChallengeService(new CreateChallengeRequestValidator(), repository);

        var request = ValidRequest();
        request = new CreateChallengeRequest
        {
            Name = " ",
            Description = request.Description,
            Width = request.Width,
            Height = request.Height,
            StartX = request.StartX,
            StartY = request.StartY,
            GoalX = request.GoalX,
            GoalY = request.GoalY,
            Obstacles = request.Obstacles,
            HiddenMaps = request.HiddenMaps
        };

        var result = await service.CreateAsync(request);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Challenge).IsNull();
        await Assert.That(result.Errors.Any(error => error.Contains("Название"))).IsTrue();
        await Assert.That(repository.Created).IsNull();
    }

    [Test]
    public async Task CreateAsync_GoalEqualsStart_ReturnsValidationError()
    {
        var service = new CreateChallengeService(
            new CreateChallengeRequestValidator(),
            new FakeChallengeRepository());

        var request = new CreateChallengeRequest
        {
            Name = "Испытание",
            Description = "Описание",
            Width = 3,
            Height = 3,
            StartX = 1,
            StartY = 1,
            GoalX = 1,
            GoalY = 1,
            Obstacles = [],
            HiddenMaps = []
        };

        var result = await service.CreateAsync(request);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Any(error => error.Contains("Цель не может совпадать"))).IsTrue();
    }

    [Test]
    public async Task CreateAsync_UnreachableGoal_ReturnsValidationError()
    {
        var service = new CreateChallengeService(
            new CreateChallengeRequestValidator(),
            new FakeChallengeRepository());

        var request = new CreateChallengeRequest
        {
            Name = "Испытание",
            Description = "Описание",
            Width = 3,
            Height = 3,
            StartX = 0,
            StartY = 0,
            GoalX = 2,
            GoalY = 2,
            Obstacles =
            [
                new() { X = 0, Y = 1 },
                new() { X = 1, Y = 1 },
                new() { X = 2, Y = 1 }
            ],
            HiddenMaps = []
        };

        var result = await service.CreateAsync(request);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Any(error => error.Contains("недостижима"))).IsTrue();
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
}
