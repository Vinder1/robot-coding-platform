namespace RobotCodingPlatform.Web.Features.Challenge;

public class Challenge
{
    public Guid Id { get; init; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public int Width { get; set; }
    public int Height { get; set; }
    public int StartX { get; set; }
    public int StartY { get; set; }
    public int GoalX { get; set; }
    public int GoalY { get; set; }
    public List<ChallengeObstacle> Obstacles { get; set; } = [];
    /// <summary>
    /// Скрытые карты, которые проверяются после основной. Пользователю они не показываются.
    /// </summary>
    public List<ChallengeHiddenMap> HiddenMaps { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ChallengeObstacle
{
    public int X { get; set; }
    public int Y { get; set; }
}

public class ChallengeHiddenMap
{
    public Guid Id { get; init; }
    public Guid ChallengeId { get; set; }
    public string Name { get; set; } = null!;
    public int Position { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int StartX { get; set; }
    public int StartY { get; set; }
    public int GoalX { get; set; }
    public int GoalY { get; set; }
    public List<ChallengeHiddenMapObstacle> Obstacles { get; set; } = [];
}

public class ChallengeHiddenMapObstacle
{
    public int X { get; set; }
    public int Y { get; set; }
}
