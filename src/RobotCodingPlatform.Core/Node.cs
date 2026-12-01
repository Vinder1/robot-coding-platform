namespace RobotCodingPlatform.Core;

public abstract record Node(int Line);

public record ActionCommand(string Name, List<Node> Arguments, int Line) : Node(Line);

public sealed record IfStatement(Condition Condition, List<Node> Children, List<Node>? ElseChildren, int Line)
    : Node(Line);

public record WhileStatement(Condition Condition, List<Node> Children, int Line) : Node(Line);

public record RepeatStatement(Node Count, List<Node> Children, int Line) : Node(Line);

public record LetStatement(string Name, Node Value, int Line) : Node(Line);

public record AssignmentStatement(string Name, Node Value, int Line) : Node(Line);

public record Variable(string Name, int Line) : Node(Line);

public record NumberLiteral(int Value, int Line) : Node(Line);

public record BinaryExpression(Node Left, string Op, Node Right, int Line) : Node(Line);