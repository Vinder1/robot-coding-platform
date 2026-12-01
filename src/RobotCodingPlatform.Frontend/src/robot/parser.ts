import { RobotSyntaxError } from './syntaxError';
import type {
  CommandToken,
  ComparisonOperator,
  Condition,
  Expression,
  Node,
  Token,
} from './types';

const KEYWORDS = new Set(['if', 'else', 'while', 'and', 'or', 'not', 'true', 'false']);
const COMPARISON_OPS = new Set<string>(['==', '!=', '<', '>', '<=', '>=']);

function tokenToString(token: Token): string {
  switch (token.kind) {
    case 'command':
      return `Command '${token.text}'`;
    case 'number':
      return `Number '${token.value}'`;
    case 'operator':
      return `Operator '${token.text}'`;
    default:
      return token.kind;
  }
}

/**
 * Повторяет Parser из RobotCodingPlatform.Core:
 * команды с аргументами, if/else/while/repeat, let и присваивание,
 * условия and/or/not, сравнения и арифметические выражения.
 */
export class Parser {
  private position = 0;

  constructor(private readonly tokens: Token[]) {}

  static parse(tokens: Token[]): Node[] {
    const parser = new Parser(tokens);
    const result = parser.parseBlock();

    if (parser.position < tokens.length) {
      const token = tokens[parser.position]!;
      throw new RobotSyntaxError(`Unexpected token '${tokenToString(token)}'`, token.line);
    }

    return result;
  }

  private parseBlock(): Node[] {
    const result: Node[] = [];

    while (this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;

      if (token.kind === 'let') {
        this.position++;
        result.push(this.parseLetStatement(token.line));
        continue;
      }

      if (token.kind === 'command') {
        this.position++;
        result.push(this.parseCommandNode(token));
        continue;
      }

      if (token.kind === 'indent') {
        if (result.length === 0) {
          throw new RobotSyntaxError('Unexpected indent', token.line);
        }

        const parent = result[result.length - 1]!;

        if (parent.type !== 'if' && parent.type !== 'while' && parent.type !== 'repeat') {
          throw new RobotSyntaxError('This statement cannot have a nested block', token.line);
        }

        this.position++;
        parent.children = this.parseBlock();

        const dedent = this.tokens[this.position];
        if (!dedent || dedent.kind !== 'dedent') {
          throw new RobotSyntaxError('Block is not closed', token.line);
        }
        this.position++;

        if (parent.type === 'if') {
          const next = this.tokens[this.position];
          if (next && next.kind === 'command' && next.text === 'else') {
            this.position++;

            const eol = this.tokens[this.position];
            if (!eol || eol.kind !== 'eol') {
              throw new RobotSyntaxError("Expected end of line after 'else'", next.line);
            }
            this.position++;

            const indent = this.tokens[this.position];
            if (!indent || indent.kind !== 'indent') {
              throw new RobotSyntaxError("'else' requires an indented block", next.line);
            }
            this.position++;

            parent.elseChildren = this.parseBlock();

            const elseDedent = this.tokens[this.position];
            if (!elseDedent || elseDedent.kind !== 'dedent') {
              throw new RobotSyntaxError("'else' block is not closed", next.line);
            }
            this.position++;
          }
        }

        continue;
      }

      if (token.kind === 'dedent') {
        return result;
      }

      if (token.kind === 'number') {
        throw new RobotSyntaxError(`Unexpected number '${token.value}'`, token.line);
      }

      if (token.kind === 'operator') {
        throw new RobotSyntaxError(`Unexpected operator '${token.text}'`, token.line);
      }

      throw new RobotSyntaxError(`Unexpected '${token.kind}'`, token.line);
    }

    return result;
  }

  private parseLetStatement(line: number): Node {
    const nameToken = this.tokens[this.position];
    if (!nameToken || nameToken.kind !== 'command') {
      throw new RobotSyntaxError("Expected variable name after 'let'", line);
    }

    const name = nameToken.text;
    if (KEYWORDS.has(name)) {
      throw new RobotSyntaxError(
        `'${name}' is a keyword and cannot be a variable name`,
        nameToken.line,
      );
    }
    this.position++;

    const assign = this.tokens[this.position];
    if (!assign || assign.kind !== 'assign') {
      throw new RobotSyntaxError("Expected '=' after variable name", line);
    }
    this.position++;

    const value = this.parseExpression();
    this.consumeEndOfLine(line);

    return { type: 'let', name, value, line };
  }

  private parseCommandNode(keyword: CommandToken): Node {
    const name = keyword.text;
    const line = keyword.line;
    const isConditional = name === 'if' || name === 'while';
    const isRepeat = name === 'repeat';

    if (!isConditional && !isRepeat && KEYWORDS.has(name)) {
      throw new RobotSyntaxError(`'${name}' cannot be used as a command`, line);
    }

    const condition = isConditional ? this.parseCondition() : null;

    if (!isConditional && !isRepeat) {
      const next = this.tokens[this.position];
      if (next && next.kind === 'assign') {
        this.position++;
        const value = this.parseExpression();
        this.consumeEndOfLine(line);
        return { type: 'assign', name, value, line };
      }
    }

    if (isRepeat) {
      const count = this.parseExpression();
      this.consumeEndOfLine(line);

      const indent = this.tokens[this.position];
      if (!indent || indent.kind !== 'indent') {
        throw new RobotSyntaxError("'repeat' requires an indented block", line);
      }

      return { type: 'repeat', count, children: [], line };
    }

    const args: Expression[] = [];
    let endOfLine = false;

    while (!endOfLine && this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;

      if (token.kind === 'number') {
        if (isConditional) {
          throw new RobotSyntaxError('Unexpected argument after condition', token.line);
        }
        args.push({ type: 'number', value: token.value, line: token.line });
        this.position++;
      } else if (token.kind === 'command' && !KEYWORDS.has(token.text)) {
        if (isConditional) {
          throw new RobotSyntaxError('Unexpected argument after condition', token.line);
        }
        args.push({ type: 'variable', name: token.text, line: token.line });
        this.position++;
      } else if (token.kind === 'eol') {
        endOfLine = true;
        this.position++;
      } else if (token.kind === 'command') {
        throw new RobotSyntaxError(`Expected end of line, got '${token.text}'`, token.line);
      } else if (token.kind === 'operator') {
        throw new RobotSyntaxError(`Unexpected operator '${token.text}'`, token.line);
      } else {
        throw new RobotSyntaxError(`Unexpected '${token.kind}'`, token.line);
      }
    }

    if (!endOfLine) {
      throw new RobotSyntaxError('Expected end of line, got end of input', line);
    }

    if (isConditional) {
      const next = this.tokens[this.position];
      if (!next || next.kind !== 'indent') {
        throw new RobotSyntaxError(`'${name}' requires an indented block`, line);
      }
    }

    if (name === 'if') {
      return { type: 'if', condition: condition!, children: [], elseChildren: null, line };
    }

    if (name === 'while') {
      return { type: 'while', condition: condition!, children: [], line };
    }

    return { type: 'action', name, args, line };
  }

  private consumeEndOfLine(line: number): void {
    const token = this.tokens[this.position];
    if (!token) {
      throw new RobotSyntaxError('Expected end of line, got end of input', line);
    }

    if (token.kind !== 'eol') {
      throw new RobotSyntaxError(`Expected end of line, got '${tokenToString(token)}'`, token.line);
    }

    this.position++;
  }

  private parseExpression(): Expression {
    return this.parseAdditive();
  }

  private parseAdditive(): Expression {
    let left = this.parseMultiplicative();

    while (this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;
      if (token.kind !== 'plus' && token.kind !== 'minus') break;

      const op = token.kind === 'plus' ? '+' : '-';
      this.position++;
      const right = this.parseMultiplicative();
      left = { type: 'binary', left, op, right, line: left.line };
    }

    return left;
  }

  private parseMultiplicative(): Expression {
    let left = this.parsePrimary();

    while (this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;
      if (token.kind !== 'star' && token.kind !== 'slash') break;

      const op = token.kind === 'star' ? '*' : '/';
      this.position++;
      const right = this.parsePrimary();
      left = { type: 'binary', left, op, right, line: left.line };
    }

    return left;
  }

  private parsePrimary(): Expression {
    if (this.position >= this.tokens.length) {
      const line = this.tokens.length > 0 ? this.tokens[this.tokens.length - 1]!.line : 1;
      throw new RobotSyntaxError('Expected expression, got end of input', line);
    }

    const token = this.tokens[this.position]!;

    if (token.kind === 'lparen') {
      this.position++;
      const inner = this.parseExpression();

      const closing = this.tokens[this.position];
      if (!closing || closing.kind !== 'rparen') {
        throw new RobotSyntaxError("Expected ')'", closing?.line ?? token.line);
      }
      this.position++;
      return inner;
    }

    if (token.kind === 'number') {
      this.position++;
      return { type: 'number', value: token.value, line: token.line };
    }

    if (token.kind === 'command' && !KEYWORDS.has(token.text)) {
      this.position++;
      return { type: 'variable', name: token.text, line: token.line };
    }

    throw new RobotSyntaxError(`Expected expression, got '${tokenToString(token)}'`, token.line);
  }

  private parseCondition(): Condition {
    return this.parseOr();
  }

  private parseOr(): Condition {
    let left = this.parseAnd();

    while (this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;
      if (token.kind !== 'command' || token.text !== 'or') break;

      this.position++;
      left = { type: 'or', left, right: this.parseAnd() };
    }

    return left;
  }

  private parseAnd(): Condition {
    let left = this.parseNot();

    while (this.position < this.tokens.length) {
      const token = this.tokens[this.position]!;
      if (token.kind !== 'command' || token.text !== 'and') break;

      this.position++;
      left = { type: 'and', left, right: this.parseNot() };
    }

    return left;
  }

  private parseNot(): Condition {
    const token = this.tokens[this.position];

    if (token && token.kind === 'command' && token.text === 'not') {
      this.position++;
      return { type: 'not', inner: this.parseNot() };
    }

    return this.parsePrimaryCondition();
  }

  private parsePrimaryCondition(): Condition {
    if (this.position >= this.tokens.length) {
      const line = this.tokens.length > 0 ? this.tokens[this.tokens.length - 1]!.line : 1;
      throw new RobotSyntaxError('Expected condition, got end of input', line);
    }

    const token = this.tokens[this.position]!;

    if (token.kind === 'lparen') {
      this.position++;
      const inner = this.parseCondition();

      const closing = this.tokens[this.position];
      if (!closing || closing.kind !== 'rparen') {
        throw new RobotSyntaxError("Expected ')'", closing?.line ?? token.line);
      }
      this.position++;
      return inner;
    }

    if (token.kind === 'command' && (token.text === 'true' || token.text === 'false')) {
      this.position++;
      return { type: 'bool', value: token.text === 'true' };
    }

    if (token.kind === 'command' && !KEYWORDS.has(token.text)) {
      const left: Expression = { type: 'variable', name: token.text, line: token.line };
      this.position++;

      const next = this.tokens[this.position];
      if (next && next.kind === 'operator' && COMPARISON_OPS.has(next.text)) {
        this.position++;
        const right = this.parseExpression();
        return {
          type: 'comparison',
          left,
          op: next.text as ComparisonOperator,
          right,
        };
      }

      return { type: 'sensor', name: token.text };
    }

    if (token.kind === 'number') {
      const left: Expression = { type: 'number', value: token.value, line: token.line };
      this.position++;

      const next = this.tokens[this.position];
      if (next && next.kind === 'operator' && COMPARISON_OPS.has(next.text)) {
        this.position++;
        const right = this.parseExpression();
        return {
          type: 'comparison',
          left,
          op: next.text as ComparisonOperator,
          right,
        };
      }

      throw new RobotSyntaxError('Expected comparison operator after number', token.line);
    }

    throw new RobotSyntaxError(
      `Expected condition, got '${tokenToString(token)}'`,
      token.line,
    );
  }
}

export function parse(tokens: Token[]): Node[] {
  return Parser.parse(tokens);
}
