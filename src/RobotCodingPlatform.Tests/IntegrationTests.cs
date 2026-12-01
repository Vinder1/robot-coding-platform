using RobotCodingPlatform.Core;

namespace RobotCodingPlatform.Tests;

public class IntegrationTests
{
    [Fact]
    public void Interpreter_ExecutesConditionalLoop_Successfully()
    {
        var code = """
                   while not wall_forward
                       move 1
                   """;

        var map = new GameMap(3, 3, goal: (0, 1), obstacles: [(0, 2)]);
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_IfElseBranching_ExecutesCorrectBranch()
    {
        var code = """
                   if wall_left
                       turn_right
                   else
                       turn_left
                   """;

        var map = new GameMap(3, 3, goal: (1, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        robot.ExecuteCommand("move", [1]);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ComplexLogicalConditions_AndOrNot_WorksCorrectly()
    {
        var code = """
                   while not wall_forward and (wall_left or wall_right)
                       move 1
                   """;

        var map = new GameMap(3, 4, goal: (1, 2), obstacles: [(0, 0), (2, 1)]);
        var robot = new Robot(map, 1);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_SequentialWhileLoopsWithTurn_ExecutesCorrectl()
    {
        var code = """
                   while not wall_forward
                       move 1
                   turn_right
                   while not wall_forward
                       move 1
                   """;

        var map = new GameMap(4, 4, goal: (3, 3));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_NestedWhileLoops_ExecutesSuccessfully()
    {
        var code = """
                   while not wall_forward
                       while not wall_right
                           turn_right
                       move 1
                   """;

        var map = new GameMap(3, 3, goal: (2, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ExecutesRepeat_Successfully()
    {
        var code = """
                   repeat 3
                       move 1
                   """;

        var map = new GameMap(5, 5, goal: (0, 3));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ExecutesNestedRepeat_Successfully()
    {
        var code = """
                   repeat 2
                       repeat 2
                           move 1
                   """;

        var map = new GameMap(5, 5, goal: (0, 4));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_VariableDeclarationAndUse()
    {
        var code = """
                   let steps = 4
                   move steps
                   """;

        var map = new GameMap(5, 5, goal: (0, 4));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ArithmeticInLet()
    {
        var code = """
                   let x = 2 + 3 * 4
                   move x
                   """;

        var map = new GameMap(20, 20, goal: (0, 14));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ParenthesesInExpression()
    {
        var code = """
                   let x = (2 + 3) * 4
                   move x
                   """;

        var map = new GameMap(25, 25, goal: (0, 20));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_VariableAssignment()
    {
        var code = """
                   let x = 5
                   x = 10
                   move x
                   """;

        var map = new GameMap(20, 20, goal: (0, 10));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ComparisonInIf()
    {
        var code = """
                   let x = 5
                   if x < 10
                       move 3
                   """;

        var map = new GameMap(5, 5, goal: (0, 3));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_CounterInWhileLoop()
    {
        var code = """
                   let i = 0
                   while i < 4
                       move 1
                       i = i + 1
                   """;

        var map = new GameMap(5, 5, goal: (0, 4));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_VariableInRepeat()
    {
        var code = """
                   let n = 3
                   repeat n
                       move 1
                   """;

        var map = new GameMap(5, 5, goal: (0, 3));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ExpressionInRepeat()
    {
        var code = """
                   repeat 2 + 1
                       move 1
                   """;

        var map = new GameMap(5, 5, goal: (0, 3));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_MultipleVariablesInteraction()
    {
        var code = """
                   let a = 2
                   let b = 3
                   let c = a + b
                   move c
                   """;

        var map = new GameMap(10, 10, goal: (0, 5));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_IfElseWithVariableComparison()
    {
        var code = """
                   let x = 10
                   if x > 5
                       move 2
                   else
                       move 10
                   """;

        var map = new GameMap(5, 5, goal: (0, 2));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_ComplexScenario_CombinesAllFeatures()
    {
        var code = """
                   let steps = 2
                   let total = 0
                   repeat steps
                       move 1
                       total = total + 1
                   while total < 5
                       move 1
                       total = total + 1
                   """;

        var map = new GameMap(10, 10, goal: (0, 5));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        interpreter.Interpret(ast);

        Assert.True(robot.IsGoalReached);
    }

    [Fact]
    public void Interpreter_UndeclaredVariable_Throws()
    {
        var code = "move x";
        var map = new GameMap(5, 5, (0, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        var ex = Assert.Throws<InvalidOperationException>(() => interpreter.Interpret(ast));
        Assert.Contains("not declared", ex.Message);
    }

    [Fact]
    public void Interpreter_DuplicateLet_Throws()
    {
        var code = """
                   let x = 1
                   let x = 2
                   """;
        var map = new GameMap(5, 5, (0, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        var ex = Assert.Throws<InvalidOperationException>(() => interpreter.Interpret(ast));
        Assert.Contains("already declared", ex.Message);
    }

    [Fact]
    public void Interpreter_AssignmentToUndeclared_Throws()
    {
        var code = "x = 5";
        var map = new GameMap(5, 5, (0, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        var ex = Assert.Throws<InvalidOperationException>(() => interpreter.Interpret(ast));
        Assert.Contains("not declared", ex.Message);
    }

    [Fact]
    public void Interpreter_DivisionByZero_Throws()
    {
        var code = "let x = 10 / 0";
        var map = new GameMap(5, 5, (0, 0));
        var robot = new Robot(map);

        var tokens = Lexer.Tokenize(code);
        var ast = Parser.Parse(tokens);
        var interpreter = new Interpreter(robot);

        var ex = Assert.Throws<InvalidOperationException>(() => interpreter.Interpret(ast));
        Assert.Contains("Division by zero", ex.Message);
    }
}