using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RobotCodingPlatform.CodeGeneration;

/// <summary>
/// Generates the body of the single method marked with <c>[Collector]</c>.
/// The body invokes every static extension method marked with <c>[PickMe]</c>,
/// ordered by containing type and method name (ordinal) to keep output deterministic.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class CollectorGenerator : IIncrementalGenerator
{
    private const string PickMeAttributeMetadataName = "RobotCodingPlatform.CodeGeneration.PickMeAttribute";
    private const string CollectorAttributeMetadataName = "RobotCodingPlatform.CodeGeneration.CollectorAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx =>
            ctx.AddSource(AttributesSource.HintName, SourceText.From(AttributesSource.Code, Encoding.UTF8)));

        var pickMes = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                PickMeAttributeMetadataName,
                static (node, _) => node is MethodDeclarationSyntax,
                static (ctx, ct) => TransformPickMe(ctx, ct))
            .Where(static candidate => candidate is not null)
            .Select(static (candidate, _) => candidate!);

        var collectors = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                CollectorAttributeMetadataName,
                static (node, _) => node is MethodDeclarationSyntax,
                static (ctx, ct) => TransformCollector(ctx, ct))
            .Where(static candidate => candidate is not null)
            .Select(static (candidate, _) => candidate!);

        var input = pickMes.Collect().Combine(collectors.Collect());

        context.RegisterSourceOutput(input, static (spc, source) =>
            Execute(spc, source.Left, source.Right));
    }

    private static PickMeCandidate? TransformPickMe(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetSymbol is not IMethodSymbol method)
        {
            return null;
        }

        var type = method.ContainingType;
        if (type is null)
        {
            return null;
        }

        var isValid =
            method.IsStatic &&
            method.IsExtensionMethod &&
            !method.IsGenericMethod &&
            method.Parameters.Length == 1 &&
            type.IsStatic &&
            !type.IsGenericType &&
            !type.IsFileLocal &&
            IsAccessibleFromSameAssembly(method.DeclaredAccessibility) &&
            IsAccessibleFromSameAssembly(type.DeclaredAccessibility);

        return new PickMeCandidate(
            ContainingTypeDisplay: type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ContainingTypeName: type.ToDisplayString(),
            MethodName: method.Name,
            Namespace: GetNamespace(type),
            TypeName: type.Name,
            TypeAccessibility: AccessibilityKeyword(type.DeclaredAccessibility),
            IsValid: isValid,
            ParameterTypeDisplay: method.Parameters.Length == 1
                ? method.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                : string.Empty,
            Location: LocationInfo.From(method.Locations.FirstOrDefault()));
    }

    private static CollectorCandidate? TransformCollector(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetSymbol is not IMethodSymbol method)
        {
            return null;
        }

        if (context.TargetNode is not MethodDeclarationSyntax syntax)
        {
            return null;
        }

        var type = method.ContainingType;
        if (type is null)
        {
            return null;
        }

        var reasons = new List<string>();

        if (!syntax.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            reasons.Add("it must be declared partial");
        }

        if (syntax.Body is not null || syntax.ExpressionBody is not null)
        {
            reasons.Add("the [Collector] method must be a declaration without a body");
        }

        if (!method.IsStatic)
        {
            reasons.Add("it must be static");
        }

        if (!method.IsExtensionMethod)
        {
            reasons.Add("it must be an extension method on the builder");
        }

        if (!method.ReturnsVoid)
        {
            reasons.Add("it must return void");
        }

        if (method.IsGenericMethod)
        {
            reasons.Add("it must not be generic");
        }

        if (method.Parameters.Length != 1)
        {
            reasons.Add("it must have exactly one parameter");
        }

        if (type.IsFileLocal)
        {
            reasons.Add("its containing type must not be file-local");
        }

        return new CollectorCandidate(
            ContainingTypeDisplay: type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ContainingTypeName: type.ToDisplayString(),
            Namespace: GetNamespace(type),
            TypeName: type.Name,
            TypeAccessibility: AccessibilityKeyword(type.DeclaredAccessibility),
            MethodName: method.Name,
            MethodAccessibility: AccessibilityKeyword(method.DeclaredAccessibility),
            ParameterName: method.Parameters.Length == 1 ? method.Parameters[0].Name : "builder",
            ParameterTypeDisplay: method.Parameters.Length == 1
                ? method.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                : string.Empty,
            IsNested: type.ContainingType is not null,
            IsValid: reasons.Count == 0,
            InvalidReason: reasons.Count == 0 ? null : string.Join("; ", reasons),
            Location: LocationInfo.From(method.Locations.FirstOrDefault()));
    }

    private static void Execute(
        SourceProductionContext context,
        ImmutableArray<PickMeCandidate> pickMes,
        ImmutableArray<CollectorCandidate> collectors)
    {
        if (collectors.IsDefaultOrEmpty)
        {
            if (!pickMes.IsDefaultOrEmpty)
            {
                var first = pickMes[0];
                context.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.MissingCollector,
                    first.Location.ToLocation(),
                    $"{first.ContainingTypeName}.{first.MethodName}"));
            }

            return;
        }

        if (collectors.Length > 1)
        {
            foreach (var collector in collectors)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.MultipleCollectors,
                    collector.Location.ToLocation(),
                    $"{collector.ContainingTypeName}.{collector.MethodName}"));
            }

            return;
        }

        var target = collectors[0];

        if (!target.IsValid)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.InvalidCollector,
                target.Location.ToLocation(),
                $"{target.ContainingTypeName}.{target.MethodName}",
                target.InvalidReason));

            return;
        }

        if (target.IsNested)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.NestedCollectorType,
                target.Location.ToLocation(),
                target.ContainingTypeDisplay));

            return;
        }

        var calls = new List<PickMeCandidate>(pickMes.Length);

        foreach (var pickMe in pickMes)
        {
            if (!pickMe.IsValid)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.InvalidPickMe,
                    pickMe.Location.ToLocation(),
                    $"{pickMe.ContainingTypeName}.{pickMe.MethodName}"));

                continue;
            }

            if (!string.Equals(pickMe.ParameterTypeDisplay, target.ParameterTypeDisplay, StringComparison.Ordinal))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.IncompatiblePickMeParameter,
                    pickMe.Location.ToLocation(),
                    $"{pickMe.ContainingTypeName}.{pickMe.MethodName}",
                    pickMe.ParameterTypeDisplay,
                    target.ParameterTypeDisplay));

                continue;
            }

            calls.Add(pickMe);
        }

        calls.Sort(static (left, right) =>
        {
            var byType = string.CompareOrdinal(left.ContainingTypeDisplay, right.ContainingTypeDisplay);
            return byType != 0 ? byType : string.CompareOrdinal(left.MethodName, right.MethodName);
        });

        var source = SourceEmitter.Emit(target, calls);
        context.AddSource(SourceEmitter.HintName(target), SourceText.From(source, Encoding.UTF8));
    }

    private static string GetNamespace(INamedTypeSymbol type) =>
        type.ContainingNamespace is { IsGlobalNamespace: false } ns
            ? ns.ToDisplayString()
            : string.Empty;

    private static bool IsAccessibleFromSameAssembly(Accessibility accessibility) =>
        accessibility is Accessibility.Public
            or Accessibility.Internal
            or Accessibility.ProtectedOrInternal;

    private static string AccessibilityKeyword(Accessibility accessibility) => accessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Internal => "internal",
        Accessibility.Protected => "protected",
        Accessibility.Private => "private",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        _ => string.Empty
    };
}
