namespace RobotCodingPlatform.Core;

public static class Parser
{
    private static readonly HashSet<string> Keywords =
        ["if", "else", "while", "and", "or", "not", "true", "false"];

    private static readonly HashSet<string> ComparisonOps = ["==", "!=", "<", ">", "<=", ">="];

    public static List<Node> Parse(IReadOnlyList<Token> tokens)
    {
        var position = 0;
        var result = ParseBlock(tokens, ref position);
        if (position < tokens.Count)
            throw new SyntaxError($"Unexpected token '{tokens[position]}'", tokens[position].Line);
        return result;
    }

    private static List<Node> ParseBlock(IReadOnlyList<Token> tokens, ref int position)
    {
        var result = new List<Node>();
        while (position < tokens.Count)
        {
            var token = tokens[position];
            switch (token)
            {
                case MarkerToken { Kind: TokenKind.Let } letToken:
                    position++;
                    result.Add(ParseLetStatement(tokens, ref position, letToken));
                    break;
                case CommandToken commandToken:
                    position++;
                    result.Add(ParseCommandNode(tokens, ref position, commandToken));
                    break;
                case MarkerToken { Kind: TokenKind.Indent } indentToken:
                    if (result.Count == 0)
                        throw new SyntaxError("Unexpected indent", indentToken.Line);
                    var parent = result[^1];
                    if (parent is not (IfStatement or WhileStatement or RepeatStatement))
                        throw new SyntaxError("This statement cannot have a nested block", indentToken.Line);
                    position++;
                    var children = ParseBlock(tokens, ref position);
                    result[^1] = parent switch
                    {
                        IfStatement ifs => ifs with { Children = children },
                        WhileStatement wLoop => wLoop with { Children = children },
                        RepeatStatement rLoop => rLoop with { Children = children },
                        _ => parent
                    };
                    if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Dedent })
                        throw new SyntaxError("Block is not closed", indentToken.Line);
                    position++;
                    if (result[^1] is IfStatement ifNode &&
                        position < tokens.Count &&
                        tokens[position] is CommandToken { Text: "else" } elseToken)
                    {
                        position++;
                        if (position >= tokens.Count || tokens[position] is not MarkerToken
                            {
                                Kind: TokenKind.EndOfLine
                            })
                            throw new SyntaxError("Expected end of line after 'else'", elseToken.Line);
                        position++;
                        if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Indent })
                            throw new SyntaxError("'else' requires an indented block", elseToken.Line);
                        position++;
                        var elseChildren = ParseBlock(tokens, ref position);
                        if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Dedent })
                            throw new SyntaxError("'else' block is not closed", elseToken.Line);
                        position++;
                        result[^1] = ifNode with { ElseChildren = elseChildren };
                    }

                    break;
                case MarkerToken { Kind: TokenKind.Dedent }:
                    return result;
                case MarkerToken markerToken:
                    throw new SyntaxError($"Unexpected '{markerToken.Kind}'", markerToken.Line);
                case NumberToken numberToken:
                    throw new SyntaxError($"Unexpected number '{numberToken.Number}'", numberToken.Line);
                case OperatorToken operatorToken:
                    throw new SyntaxError($"Unexpected operator '{operatorToken.Text}'", operatorToken.Line);
                default:
                    throw new SyntaxError($"Unexpected token '{token}'", token.Line);
            }
        }

        return result;
    }

    private static Node ParseLetStatement(IReadOnlyList<Token> tokens, ref int position, MarkerToken letToken)
    {
        if (position >= tokens.Count || tokens[position] is not CommandToken nameToken)
            throw new SyntaxError("Expected variable name after 'let'", letToken.Line);
        var name = nameToken.Text;
        if (Keywords.Contains(name))
            throw new SyntaxError($"'{name}' is a keyword and cannot be a variable name", nameToken.Line);
        position++;

        if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Assign })
            throw new SyntaxError("Expected '=' after variable name", letToken.Line);
        position++;

        var value = ParseExpression(tokens, ref position);
        ConsumeEndOfLine(tokens, ref position, letToken.Line);
        return new LetStatement(name, value, letToken.Line);
    }

    private static Node ParseCommandNode(IReadOnlyList<Token> tokens, ref int position, CommandToken keyword)
    {
        var name = keyword.Text;
        var line = keyword.Line;
        var isConditional = name is "if" or "while";
        var isRepeat = name == "repeat";

        if (!isConditional && !isRepeat && Keywords.Contains(name))
            throw new SyntaxError($"'{name}' cannot be used as a command", line);

        Condition? condition = null;
        if (isConditional)
            condition = ParseCondition(tokens, ref position);

        if (!isConditional && !isRepeat &&
            position < tokens.Count &&
            tokens[position] is MarkerToken { Kind: TokenKind.Assign })
        {
            position++;
            var value = ParseExpression(tokens, ref position);
            ConsumeEndOfLine(tokens, ref position, line);
            return new AssignmentStatement(name, value, line);
        }

        if (isRepeat)
        {
            var count = ParseExpression(tokens, ref position);
            ConsumeEndOfLine(tokens, ref position, line);
            if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Indent })
                throw new SyntaxError("'repeat' requires an indented block", line);
            return new RepeatStatement(count, [], line);
        }

        var arguments = new List<Node>();
        var endOfLine = false;
        while (!endOfLine && position < tokens.Count)
        {
            switch (tokens[position])
            {
                case NumberToken numberToken:
                    if (isConditional)
                        throw new SyntaxError($"Unexpected argument after condition", numberToken.Line);
                    arguments.Add(new NumberLiteral(numberToken.Number, numberToken.Line));
                    position++;
                    break;
                case CommandToken cmd when !Keywords.Contains(cmd.Text):
                    if (isConditional)
                        throw new SyntaxError($"Unexpected argument after condition", cmd.Line);
                    arguments.Add(new Variable(cmd.Text, cmd.Line));
                    position++;
                    break;
                case MarkerToken { Kind: TokenKind.EndOfLine }:
                    endOfLine = true;
                    position++;
                    break;
                case CommandToken extra:
                    throw new SyntaxError($"Expected end of line, got '{extra.Text}'", extra.Line);
                case OperatorToken op:
                    throw new SyntaxError($"Unexpected operator '{op.Text}'", op.Line);
                case MarkerToken m:
                    throw new SyntaxError($"Unexpected '{m.Kind}'", m.Line);
                default:
                    throw new SyntaxError($"Unexpected token '{tokens[position]}'", tokens[position].Line);
            }
        }

        if (!endOfLine)
            throw new SyntaxError("Expected end of line, got end of input", line);

        if (isConditional &&
            (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.Indent }))
            throw new SyntaxError($"'{name}' requires an indented block", line);

        return name switch
        {
            "if" => new IfStatement(condition!, [], null, line),
            "while" => new WhileStatement(condition!, [], line),
            _ => new ActionCommand(name, arguments, line)
        };
    }

    private static void ConsumeEndOfLine(IReadOnlyList<Token> tokens, ref int position, int line)
    {
        if (position >= tokens.Count)
            throw new SyntaxError("Expected end of line, got end of input", line);
        if (tokens[position] is not MarkerToken { Kind: TokenKind.EndOfLine })
            throw new SyntaxError($"Expected end of line, got '{tokens[position]}'", tokens[position].Line);
        position++;
    }

    private static Node ParseExpression(IReadOnlyList<Token> tokens, ref int position)
        => ParseAdditive(tokens, ref position);

    private static Node ParseAdditive(IReadOnlyList<Token> tokens, ref int position)
    {
        var left = ParseMultiplicative(tokens, ref position);
        while (position < tokens.Count &&
               tokens[position] is MarkerToken m &&
               (m.Kind == TokenKind.Plus || m.Kind == TokenKind.Minus))
        {
            var op = m.Kind == TokenKind.Plus ? "+" : "-";
            position++;
            var right = ParseMultiplicative(tokens, ref position);
            left = new BinaryExpression(left, op, right, left.Line);
        }

        return left;
    }

    private static Node ParseMultiplicative(IReadOnlyList<Token> tokens, ref int position)
    {
        var left = ParsePrimary(tokens, ref position);
        while (position < tokens.Count &&
               tokens[position] is MarkerToken m &&
               (m.Kind == TokenKind.Star || m.Kind == TokenKind.Slash))
        {
            var op = m.Kind == TokenKind.Star ? "*" : "/";
            position++;
            var right = ParsePrimary(tokens, ref position);
            left = new BinaryExpression(left, op, right, left.Line);
        }

        return left;
    }

    private static Node ParsePrimary(IReadOnlyList<Token> tokens, ref int position)
    {
        if (position >= tokens.Count)
            throw new SyntaxError("Expected expression, got end of input",
                tokens.Count > 0 ? tokens[^1].Line : 1);

        var token = tokens[position];

        if (token is MarkerToken { Kind: TokenKind.LParen } lparen)
        {
            position++;
            var inner = ParseExpression(tokens, ref position);
            if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.RParen })
                throw new SyntaxError("Expected ')'",
                    position < tokens.Count ? tokens[position].Line : lparen.Line);
            position++;
            return inner;
        }

        if (token is NumberToken numberToken)
        {
            position++;
            return new NumberLiteral(numberToken.Number, numberToken.Line);
        }

        if (token is CommandToken cmd && !Keywords.Contains(cmd.Text))
        {
            position++;
            return new Variable(cmd.Text, cmd.Line);
        }

        throw new SyntaxError($"Expected expression, got '{token}'", token.Line);
    }

    private static Condition ParseCondition(IReadOnlyList<Token> tokens, ref int position)
        => ParseOrCondition(tokens, ref position);

    private static Condition ParseOrCondition(IReadOnlyList<Token> tokens, ref int position)
    {
        var left = ParseAndCondition(tokens, ref position);
        while (position < tokens.Count && tokens[position] is CommandToken { Text: "or" })
        {
            position++;
            left = new OrCondition(left, ParseAndCondition(tokens, ref position));
        }

        return left;
    }

    private static Condition ParseAndCondition(IReadOnlyList<Token> tokens, ref int position)
    {
        var left = ParseNotCondition(tokens, ref position);
        while (position < tokens.Count && tokens[position] is CommandToken { Text: "and" })
        {
            position++;
            left = new AndCondition(left, ParseNotCondition(tokens, ref position));
        }

        return left;
    }

    private static Condition ParseNotCondition(IReadOnlyList<Token> tokens, ref int position)
    {
        if (position < tokens.Count && tokens[position] is CommandToken { Text: "not" })
        {
            position++;
            return new NotCondition(ParseNotCondition(tokens, ref position));
        }

        return ParsePrimaryCondition(tokens, ref position);
    }

    private static Condition ParsePrimaryCondition(IReadOnlyList<Token> tokens, ref int position)
    {
        if (position >= tokens.Count)
            throw new SyntaxError("Expected condition, got end of input",
                tokens.Count > 0 ? tokens[^1].Line : 1);

        var token = tokens[position];

        if (token is MarkerToken { Kind: TokenKind.LParen } lparen)
        {
            position++;
            var inner = ParseCondition(tokens, ref position);
            if (position >= tokens.Count || tokens[position] is not MarkerToken { Kind: TokenKind.RParen })
                throw new SyntaxError("Expected ')'",
                    position < tokens.Count ? tokens[position].Line : lparen.Line);
            position++;
            return inner;
        }

        if (token is CommandToken { Text: "true" or "false" } boolToken)
        {
            position++;
            return new BoolLiteral(boolToken.Text == "true");
        }

        if (token is CommandToken cmd && !Keywords.Contains(cmd.Text))
        {
            var left = new Variable(cmd.Text, cmd.Line);
            position++;

            if (position < tokens.Count &&
                tokens[position] is OperatorToken op &&
                ComparisonOps.Contains(op.Text))
            {
                position++;
                var right = ParseExpression(tokens, ref position);
                return new ComparisonCondition(left, op.Text, right);
            }

            return new SensorCondition(cmd.Text);
        }

        if (token is NumberToken num)
        {
            var left = new NumberLiteral(num.Number, num.Line);
            position++;
            if (position < tokens.Count &&
                tokens[position] is OperatorToken op &&
                ComparisonOps.Contains(op.Text))
            {
                position++;
                var right = ParseExpression(tokens, ref position);
                return new ComparisonCondition(left, op.Text, right);
            }

            throw new SyntaxError("Expected comparison operator after number", num.Line);
        }

        throw new SyntaxError($"Expected condition, got '{token}'", token.Line);
    }
}