namespace RobotCodingPlatform.Core.Contracts;

public record MapPoint(int X, int Y);

public record HiddenMapDefinition(
    string Name,
    int Width,
    int Height,
    MapPoint Goal,
    List<MapPoint> Obstacles,
    int StartX,
    int StartY
);

public record RunScriptCommand(
    string Code,
    int Width,
    int Height,
    MapPoint Goal,
    List<MapPoint> Obstacles,
    int StartX,
    int StartY,
    List<HiddenMapDefinition>? HiddenMaps = null
); // наверное стоит добавить отдельный проект с контрактами чтобы сюда их не пихать
