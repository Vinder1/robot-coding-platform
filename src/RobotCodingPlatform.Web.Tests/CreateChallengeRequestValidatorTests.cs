using RobotCodingPlatform.Web.Features.Challenge.Create;

namespace RobotCodingPlatform.Web.Tests;

public class CreateChallengeRequestValidatorTests
{
    private readonly CreateChallengeRequestValidator _validator = new();

    [Test]
    public async Task Validate_ValidRequest_IsValid()
    {
        var result = await _validator.ValidateAsync(ValidRequest());

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task Validate_EmptyName_ReturnsError()
    {
        var request = WithName("");

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Название"))).IsTrue();
    }

    [Test]
    public async Task Validate_NameLongerThanLimit_ReturnsError()
    {
        var request = WithName(new string('a', 101));

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("100"))).IsTrue();
    }

    [Test]
    public async Task Validate_StartOutsideMap_ReturnsError()
    {
        var request = new CreateChallengeRequest
        {
            Name = "Испытание",
            Description = "Описание",
            Width = 3,
            Height = 3,
            StartX = 3,
            StartY = 0,
            GoalX = 2,
            GoalY = 2,
            Obstacles = [],
            HiddenMaps = []
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Стартовая точка"))).IsTrue();
    }

    [Test]
    public async Task Validate_GoalEqualsStart_ReturnsError()
    {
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

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Цель не может совпадать"))).IsTrue();
    }

    [Test]
    public async Task Validate_DuplicateObstacles_ReturnsError()
    {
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
                new() { X = 1, Y = 1 },
                new() { X = 1, Y = 1 }
            ],
            HiddenMaps = []
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("дублироваться"))).IsTrue();
    }

    [Test]
    public async Task Validate_ObstacleOutsideMap_ReturnsError()
    {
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
            Obstacles = [new() { X = 3, Y = 3 }],
            HiddenMaps = []
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Препятствие должно находиться внутри карты"))).IsTrue();
    }

    [Test]
    public async Task Validate_ObstacleOnStart_ReturnsError()
    {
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
            Obstacles = [new() { X = 0, Y = 0 }],
            HiddenMaps = []
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Стартовая точка не может совпадать"))).IsTrue();
    }

    [Test]
    public async Task Validate_ObstacleOnGoal_ReturnsError()
    {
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
            Obstacles = [new() { X = 2, Y = 2 }],
            HiddenMaps = []
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Цель не может совпадать"))).IsTrue();
    }

    [Test]
    public async Task Validate_TooManyHiddenMaps_ReturnsError()
    {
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
            Obstacles = [],
            HiddenMaps = [.. Enumerable.Range(0, CreateChallengeRequestValidator.MaxHiddenMaps + 1)
                .Select(index => ValidHiddenMap($"Скрытая {index}"))]
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Количество скрытых карт"))).IsTrue();
    }

    [Test]
    public async Task Validate_InvalidHiddenMap_ReturnsNestedError()
    {
        var request = ValidRequest();
        request = new CreateChallengeRequest
        {
            Name = request.Name,
            Description = request.Description,
            Width = request.Width,
            Height = request.Height,
            StartX = request.StartX,
            StartY = request.StartY,
            GoalX = request.GoalX,
            GoalY = request.GoalY,
            Obstacles = request.Obstacles,
            HiddenMaps =
            [
                new()
                {
                    Name = "",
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

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("Название скрытой карты"))).IsTrue();
    }

    [Test]
    public async Task Validate_UnreachableHiddenMapGoal_ReturnsNestedError()
    {
        var request = ValidRequest();
        var hiddenMap = ValidHiddenMap("Скрытая");
        hiddenMap = new CreateChallengeHiddenMap
        {
            Name = hiddenMap.Name,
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
            ]
        };

        request = new CreateChallengeRequest
        {
            Name = request.Name,
            Description = request.Description,
            Width = request.Width,
            Height = request.Height,
            StartX = request.StartX,
            StartY = request.StartY,
            GoalX = request.GoalX,
            GoalY = request.GoalY,
            Obstacles = request.Obstacles,
            HiddenMaps = [hiddenMap]
        };

        var result = await _validator.ValidateAsync(request);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("недостижима"))).IsTrue();
    }

    private static CreateChallengeRequest WithName(string name) => new()
    {
        Name = name,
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
        Obstacles = [new() { X = 1, Y = 1 }],
        HiddenMaps = [ValidHiddenMap("Скрытая")]
    };

    private static CreateChallengeHiddenMap ValidHiddenMap(string name) => new()
    {
        Name = name,
        Width = 3,
        Height = 3,
        StartX = 0,
        StartY = 0,
        GoalX = 2,
        GoalY = 2,
        Obstacles = [new() { X = 1, Y = 1 }]
    };
}
