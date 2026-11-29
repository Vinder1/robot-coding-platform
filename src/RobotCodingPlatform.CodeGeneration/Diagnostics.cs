using Microsoft.CodeAnalysis;

namespace RobotCodingPlatform.CodeGeneration;

internal static class Diagnostics
{
    private const string Category = "RobotCodingPlatform.CodeGeneration";

    public static readonly DiagnosticDescriptor InvalidPickMe = new(
        id: "RCPCG001",
        title: "Invalid [PickMe] method",
        messageFormat: "'{0}' cannot be picked: it must be a non-generic static extension method " +
                       "with exactly one parameter, declared in an accessible, non-file-local static class",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor IncompatiblePickMeParameter = new(
        id: "RCPCG002",
        title: "[PickMe] parameter type mismatch",
        messageFormat: "'{0}' takes '{1}', but the [Collector] method takes '{2}'; " +
                       "the first parameter types must match",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MultipleCollectors = new(
        id: "RCPCG003",
        title: "Multiple [Collector] methods",
        messageFormat: "'{0}' is marked with [Collector], but only one collector method is allowed per project",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidCollector = new(
        id: "RCPCG004",
        title: "Invalid [Collector] method",
        messageFormat: "'{0}' cannot be used as the collector: {1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NestedCollectorType = new(
        id: "RCPCG005",
        title: "Nested [Collector] type is not supported",
        messageFormat: "'{0}' is nested; the [Collector] method must be declared in a top-level static class",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor MissingCollector = new(
        id: "RCPCG006",
        title: "No [Collector] method found",
        messageFormat: "'{0}' is marked with [PickMe], but the project has no [Collector] method to call it from",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
