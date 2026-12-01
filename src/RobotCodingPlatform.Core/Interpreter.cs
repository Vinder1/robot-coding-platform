using System.Diagnostics;

namespace RobotCodingPlatform.Core;

public class Interpreter(IRobot robot, ExecutionLimits? limits = null)
{
    private readonly ExecutionLimits _limits = limits ?? ExecutionLimits.Default;
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly Dictionary<string, int> _variables = new();
    private int _iterations;

    public int Iterations => _iterations;
    public IReadOnlyDictionary<string, int> Variables => _variables;

    public void Interpret(IEnumerable<Node> nodes)
    {
        foreach (var node in nodes) ExecuteNode(node);
    }

    private void ExecuteNode(Node node)
    {
        CheckBudget();
        switch (node)
        {
            case ActionCommand actionCommand:
                var args = actionCommand.Arguments.Select(EvalInt).ToList();
                robot.ExecuteCommand(actionCommand.Name, args);
                break;
            case IfStatement ifs:
                if (EvaluateCondition(ifs.Condition))
                    Interpret(ifs.Children);
                else if (ifs.ElseChildren is not null)
                    Interpret(ifs.ElseChildren);
                break;
            case WhileStatement whileStatement:
                while (EvaluateCondition(whileStatement.Condition))
                {
                    CheckBudget();
                    Interpret(whileStatement.Children);
                }
                break;
            case RepeatStatement repeatStatement:
                var count = EvalInt(repeatStatement.Count);
                for (var i = 0; i < count; i++)
                {
                    CheckBudget();
                    Interpret(repeatStatement.Children);
                }
                break;
            case LetStatement letStatement:
                if (_variables.ContainsKey(letStatement.Name))
                    throw new InvalidOperationException(
                        $"Variable '{letStatement.Name}' is already declared (line {letStatement.Line})");
                _variables[letStatement.Name] = EvalInt(letStatement.Value);
                break;
            case AssignmentStatement assignment:
                if (!_variables.ContainsKey(assignment.Name))
                    throw new InvalidOperationException(
                        $"Variable '{assignment.Name}' is not declared (line {assignment.Line})");
                _variables[assignment.Name] = EvalInt(assignment.Value);
                break;
            default:
                throw new InvalidOperationException($"Unknown AST node type: {node.GetType().Name}");
        }
    }

    private int EvalInt(Node node) => node switch
    {
        NumberLiteral n => n.Value,
        Variable v => _variables.TryGetValue(v.Name, out var val)
            ? val
            : throw new InvalidOperationException($"Variable '{v.Name}' is not declared (line {v.Line})"),
        BinaryExpression b => ApplyBinary(b.Left, b.Op, b.Right),
        _ => throw new InvalidOperationException($"Cannot evaluate '{node.GetType().Name}' as integer")
    };

    private int ApplyBinary(Node left, string op, Node right)
    {
        var l = EvalInt(left);
        var r = EvalInt(right);
        return op switch
        {
            "+" => l + r,
            "-" => l - r,
            "*" => l * r,
            "/" => r == 0
                ? throw new InvalidOperationException("Division by zero")
                : l / r,
            _ => throw new InvalidOperationException($"Unknown operator '{op}'")
        };
    }

    private void CheckBudget()
    {
        _iterations++;
        if (_iterations > _limits.MaxIterations)
            throw new ExecutionLimitExceededException(
                $"Execution limit exceeded: more than {_limits.MaxIterations} iterations.");
        if (_stopwatch.Elapsed > _limits.MaxDuration)
            throw new ExecutionLimitExceededException(
                $"Execution limit exceeded: time limit of {_limits.MaxDuration.TotalSeconds:0.###} seconds.");
    }

    private bool EvaluateCondition(Condition? condition) => condition switch
    {
        BoolLiteral literal => literal.Value,
        SensorCondition sensor => robot.GetSensor(sensor.Name),
        AndCondition and => EvaluateCondition(and.Left) && EvaluateCondition(and.Right),
        OrCondition or => EvaluateCondition(or.Left) || EvaluateCondition(or.Right),
        NotCondition not => !EvaluateCondition(not.Inner),
        ComparisonCondition cmp => ApplyComparison(cmp.Left, cmp.Op, cmp.Right),
        _ => throw new InvalidOperationException("Condition is missing or unknown")
    };

    private bool ApplyComparison(Node left, string op, Node right)
    {
        var l = EvalInt(left);
        var r = EvalInt(right);
        return op switch
        {
            "==" => l == r,
            "!=" => l != r,
            "<"  => l <  r,
            ">"  => l >  r,
            "<=" => l <= r,
            ">=" => l >= r,
            _ => throw new InvalidOperationException($"Unknown comparison operator '{op}'")
        };
    }
}