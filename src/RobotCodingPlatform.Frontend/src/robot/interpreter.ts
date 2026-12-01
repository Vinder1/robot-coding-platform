import type { Robot } from './robot';
import type {
  ArithmeticOperator,
  ComparisonOperator,
  Condition,
  Expression,
  Node,
} from './types';

/**
 * Повторяет Interpreter из RobotCodingPlatform.Core:
 * команды, if/else, while, repeat, let/присваивание,
 * арифметика, сравнения и датчики.
 */
export class Interpreter {
  private iterations = 0;
  private readonly variables = new Map<string, number>();

  constructor(
    private readonly robot: Robot,
    private readonly maxIterations = 10_000,
  ) {}

  get iterationCount(): number {
    return this.iterations;
  }

  interpret(nodes: readonly Node[]): void {
    for (const node of nodes) {
      this.executeNode(node);
    }
  }

  private executeNode(node: Node): void {
    this.bumpIterations();

    switch (node.type) {
      case 'action': {
        const args = node.args.map((arg) => this.evalInt(arg));
        this.robot.executeCommand(node.name, args);
        break;
      }

      case 'if':
        if (this.evaluateCondition(node.condition)) {
          this.interpret(node.children);
        } else if (node.elseChildren) {
          this.interpret(node.elseChildren);
        }
        break;

      case 'while':
        while (this.evaluateCondition(node.condition)) {
          this.bumpIterations();
          this.interpret(node.children);
        }
        break;

      case 'repeat': {
        const count = this.evalInt(node.count);
        for (let i = 0; i < count; i++) {
          this.bumpIterations();
          this.interpret(node.children);
        }
        break;
      }

      case 'let':
        if (this.variables.has(node.name)) {
          throw new Error(`Variable '${node.name}' is already declared (line ${node.line})`);
        }
        this.variables.set(node.name, this.evalInt(node.value));
        break;

      case 'assign':
        if (!this.variables.has(node.name)) {
          throw new Error(`Variable '${node.name}' is not declared (line ${node.line})`);
        }
        this.variables.set(node.name, this.evalInt(node.value));
        break;

      default: {
        const exhaustiveCheck: never = node;
        throw new Error(`Unknown AST node type: ${String(exhaustiveCheck)}`);
      }
    }
  }

  private bumpIterations(): void {
    this.iterations++;

    if (this.iterations > this.maxIterations) {
      throw new Error(`Execution limit exceeded: more than ${this.maxIterations} iterations.`);
    }
  }

  private evalInt(node: Expression): number {
    switch (node.type) {
      case 'number':
        return node.value;

      case 'variable': {
        const value = this.variables.get(node.name);
        if (value === undefined) {
          throw new Error(`Variable '${node.name}' is not declared (line ${node.line})`);
        }
        return value;
      }

      case 'binary':
        return this.applyBinary(node.left, node.op, node.right);

      default: {
        const exhaustiveCheck: never = node;
        throw new Error(`Cannot evaluate '${String(exhaustiveCheck)}' as integer`);
      }
    }
  }

  private applyBinary(left: Expression, op: ArithmeticOperator, right: Expression): number {
    const l = this.evalInt(left);
    const r = this.evalInt(right);

    switch (op) {
      case '+':
        return l + r;
      case '-':
        return l - r;
      case '*':
        return l * r;
      case '/':
        if (r === 0) {
          throw new Error('Division by zero');
        }
        return Math.trunc(l / r);
      default: {
        const exhaustiveCheck: never = op;
        throw new Error(`Unknown operator '${String(exhaustiveCheck)}'`);
      }
    }
  }

  private evaluateCondition(condition: Condition): boolean {
    switch (condition.type) {
      case 'bool':
        return condition.value;

      case 'sensor':
        return this.robot.getSensor(condition.name);

      case 'and':
        return (
          this.evaluateCondition(condition.left) && this.evaluateCondition(condition.right)
        );

      case 'or':
        return this.evaluateCondition(condition.left) || this.evaluateCondition(condition.right);

      case 'not':
        return !this.evaluateCondition(condition.inner);

      case 'comparison':
        return this.applyComparison(condition.left, condition.op, condition.right);

      default: {
        const exhaustiveCheck: never = condition;
        throw new Error(`Condition is missing or unknown: ${String(exhaustiveCheck)}`);
      }
    }
  }

  private applyComparison(
    left: Expression,
    op: ComparisonOperator,
    right: Expression,
  ): boolean {
    const l = this.evalInt(left);
    const r = this.evalInt(right);

    switch (op) {
      case '==':
        return l === r;
      case '!=':
        return l !== r;
      case '<':
        return l < r;
      case '>':
        return l > r;
      case '<=':
        return l <= r;
      case '>=':
        return l >= r;
      default: {
        const exhaustiveCheck: never = op;
        throw new Error(`Unknown comparison operator '${String(exhaustiveCheck)}'`);
      }
    }
  }
}
