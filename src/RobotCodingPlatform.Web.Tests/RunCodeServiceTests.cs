using RobotCodingPlatform.Web.Features.Challenge;
using RobotCodingPlatform.Web.Features.Code;

namespace RobotCodingPlatform.Web.Tests;

public class RunCodeServiceTests
{
    [Test]
    public async Task Run_WhenGoalIsMissing_ReturnsInvalidMap()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.Run(new RunCodeParams
        {
            Width = 3,
            Height = 3,
            Start = new Point { X = 0, Y = 0 },
            Goal = null!,
            Obstacles = [],
            Code = "move 1"
        }, CancellationToken.None);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.InvalidMap);
        await Assert.That(result.Message.Contains("старт")).IsTrue();
    }

    [Test]
    public async Task Run_WhenStartIsMissing_ReturnsInvalidMap()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.Run(new RunCodeParams
        {
            Width = 3,
            Height = 3,
            Start = null!,
            Goal = new Point { X = 2, Y = 2 },
            Obstacles = [],
            Code = "move 1"
        }, CancellationToken.None);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.InvalidMap);
    }

    [Test]
    public async Task Run_WhenObstaclesAreMissing_ReturnsInvalidMap()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.Run(new RunCodeParams
        {
            Width = 3,
            Height = 3,
            Start = new Point { X = 0, Y = 0 },
            Goal = new Point { X = 2, Y = 2 },
            Obstacles = null!,
            Code = "move 1"
        }, CancellationToken.None);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.InvalidMap);
    }

    [Test]
    public async Task Run_WhenCodeIsEmpty_ReturnsCompilationError()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.Run(ValidParams("   "), CancellationToken.None);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Compiled).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.Compilation);
        await Assert.That(result.Message.Contains("пустым")).IsTrue();
    }

    [Test]
    public async Task Run_WhenCodeIsTooLong_ReturnsCompilationError()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.Run(ValidParams(new string('a', 20_001)), CancellationToken.None);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Compiled).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.Compilation);
        await Assert.That(result.Message.Contains("20000")).IsTrue();
    }

    [Test]
    public async Task RunChallenge_WhenChallengeDoesNotExist_ReturnsNull()
    {
        var service = new RunCodeService(null!, new FakeChallengeRepository());

        var result = await service.RunChallenge(Guid.NewGuid(), "move 1", CancellationToken.None);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task RunChallenge_WhenCodeIsEmpty_ReturnsCompilationError()
    {
        var challenge = ValidChallenge();
        var service = new RunCodeService(null!, new FakeChallengeRepository(challenge));

        var result = await service.RunChallenge(challenge.Id, " ", CancellationToken.None);

        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Success).IsFalse();
        await Assert.That(result.Compiled).IsFalse();
        await Assert.That(result.ErrorKind).IsEqualTo(RunCodeErrorKind.Compilation);
    }

    private static RunCodeParams ValidParams(string code) => new()
    {
        Width = 3,
        Height = 3,
        Start = new Point { X = 0, Y = 0 },
        Goal = new Point { X = 2, Y = 2 },
        Obstacles = [],
        Code = code
    };

    private static Challenge ValidChallenge() => new()
    {
        Id = Guid.NewGuid(),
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
