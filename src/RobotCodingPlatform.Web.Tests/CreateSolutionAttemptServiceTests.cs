using RobotCodingPlatform.Core.Contracts;
using RobotCodingPlatform.Web.Features.Challenge;
using RobotCodingPlatform.Web.Features.Solution;
using RobotCodingPlatform.Web.Features.Solution.Create;

namespace RobotCodingPlatform.Web.Tests;

public class CreateSolutionAttemptServiceTests
{
    [Test]
    public async Task CreateAsync_InvalidRequest_ReturnsValidationFailedWithoutPublishing()
    {
        var challenge = Challenge();
        var attempts = new FakeSolutionAttemptRepository();
        var publisher = new CapturingPublishEndpoint();
        var service = new CreateSolutionAttemptService(
            new CreateSolutionAttemptRequestValidator(),
            new FakeChallengeRepository(challenge),
            attempts,
            publisher);

        var result = await service.CreateAsync(
            Guid.NewGuid(),
            new CreateSolutionAttemptRequest { ChallengeId = challenge.Id, Code = " " });

        await Assert.That(result.Status).IsEqualTo(CreateSolutionAttemptStatus.ValidationFailed);
        await Assert.That(result.Attempt).IsNull();
        await Assert.That(result.Errors.Any(error => error.Contains("Код"))).IsTrue();
        await Assert.That(attempts.Added).IsNull();
        await Assert.That(publisher.PublishedMessage).IsNull();
    }

    [Test]
    public async Task CreateAsync_ChallengeNotFound_ReturnsChallengeNotFound()
    {
        var attempts = new FakeSolutionAttemptRepository();
        var publisher = new CapturingPublishEndpoint();
        var service = new CreateSolutionAttemptService(
            new CreateSolutionAttemptRequestValidator(),
            new FakeChallengeRepository(),
            attempts,
            publisher);

        var result = await service.CreateAsync(
            Guid.NewGuid(),
            new CreateSolutionAttemptRequest { ChallengeId = Guid.NewGuid(), Code = "move 1" });

        await Assert.That(result.Status).IsEqualTo(CreateSolutionAttemptStatus.ChallengeNotFound);
        await Assert.That(result.Attempt).IsNull();
        await Assert.That(result.Errors.Any(error => error.Contains("не найдено"))).IsTrue();
        await Assert.That(attempts.Added).IsNull();
        await Assert.That(publisher.PublishedMessage).IsNull();
    }

    [Test]
    public async Task CreateAsync_ValidRequest_CreatesPendingAttemptAndPublishesCommand()
    {
        var challenge = Challenge();
        var userId = Guid.NewGuid();
        var attempts = new FakeSolutionAttemptRepository();
        var publisher = new CapturingPublishEndpoint();
        var service = new CreateSolutionAttemptService(
            new CreateSolutionAttemptRequestValidator(),
            new FakeChallengeRepository(challenge),
            attempts,
            publisher);

        var result = await service.CreateAsync(
            userId,
            new CreateSolutionAttemptRequest { ChallengeId = challenge.Id, Code = "move 1" });

        await Assert.That(result.Status).IsEqualTo(CreateSolutionAttemptStatus.Created);
        await Assert.That(result.Attempt).IsNotNull();
        await Assert.That(result.Attempt!.ChallengeId).IsEqualTo(challenge.Id);
        await Assert.That(result.Attempt.UserId).IsEqualTo(userId);
        await Assert.That(result.Attempt.Code).IsEqualTo("move 1");
        await Assert.That(result.Attempt.Status).IsEqualTo(SolutionAttemptStatus.Pending.ToString());
        await Assert.That(result.Errors).IsEmpty();

        await Assert.That(attempts.Added).IsNotNull();
        await Assert.That(attempts.Added!.Id).IsEqualTo(result.Attempt.Id);
        await Assert.That(attempts.SaveChangesCount).IsEqualTo(1);

        await Assert.That(publisher.PublishedMessage).IsNotNull();
        await Assert.That(publisher.PublishedMessage).IsTypeOf<RunSolutionCommand>();
        var command = (RunSolutionCommand)publisher.PublishedMessage!;
        await Assert.That(command.AttemptId).IsEqualTo(attempts.Added.Id);
        await Assert.That(command.Code).IsEqualTo("move 1");
        await Assert.That(command.Width).IsEqualTo(5);
        await Assert.That(command.Height).IsEqualTo(4);
        await Assert.That(command.Goal).IsEqualTo(new MapPoint(4, 3));
        await Assert.That(command.StartX).IsEqualTo(0);
        await Assert.That(command.StartY).IsEqualTo(0);
        await Assert.That(command.HiddenMaps).IsNotNull();
        await Assert.That(command.HiddenMaps!.Count).IsEqualTo(2);
        await Assert.That(command.HiddenMaps[0].Name).IsEqualTo("Первая");
        await Assert.That(command.HiddenMaps[1].Name).IsEqualTo("Вторая");
    }

    [Test]
    public async Task CreateAsync_ValidRequest_UsesOrderedHiddenMaps()
    {
        var challenge = Challenge();
        var attempts = new FakeSolutionAttemptRepository();
        var publisher = new CapturingPublishEndpoint();
        var service = new CreateSolutionAttemptService(
            new CreateSolutionAttemptRequestValidator(),
            new FakeChallengeRepository(challenge),
            attempts,
            publisher);

        await service.CreateAsync(
            Guid.NewGuid(),
            new CreateSolutionAttemptRequest { ChallengeId = challenge.Id, Code = "move 1" });

        var command = (RunSolutionCommand)publisher.PublishedMessage!;
        await Assert.That(command.HiddenMaps![0].StartX).IsEqualTo(1);
        await Assert.That(command.HiddenMaps[1].StartX).IsEqualTo(0);
    }

    private static Challenge Challenge() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Испытание",
        Description = "Описание",
        Width = 5,
        Height = 4,
        StartX = 0,
        StartY = 0,
        GoalX = 4,
        GoalY = 3,
        Obstacles = [new ChallengeObstacle { X = 2, Y = 2 }],
        HiddenMaps =
        [
            new ChallengeHiddenMap
            {
                Id = Guid.NewGuid(),
                Name = "Вторая",
                Position = 1,
                Width = 3,
                Height = 3,
                StartX = 0,
                StartY = 0,
                GoalX = 2,
                GoalY = 2,
                Obstacles = []
            },
            new ChallengeHiddenMap
            {
                Id = Guid.NewGuid(),
                Name = "Первая",
                Position = 0,
                Width = 3,
                Height = 3,
                StartX = 1,
                StartY = 1,
                GoalX = 2,
                GoalY = 2,
                Obstacles = [new ChallengeHiddenMapObstacle { X = 0, Y = 0 }]
            }
        ]
    };
}
