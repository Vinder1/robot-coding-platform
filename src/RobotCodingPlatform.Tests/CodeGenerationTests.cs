using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RobotCodingPlatform.CodeGeneration;

namespace RobotCodingPlatform.Tests;

public class CodeGenerationTests
{
    private const string AttributeHintName = "RobotCodingPlatform.CodeGeneration.Attributes.g.cs";

    [Fact]
    public void CollectorBody_CallsEveryPickMeMethod_InDeterministicOrder()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static class Extensions
            {
                [PickMe]
                public static void AddSecond(this Builder builder) { }

                [PickMe]
                public static Builder AddFirst(this Builder builder) => builder;

                public static void NotPicked(this Builder builder) { }
            }

            public static partial class Registration
            {
                [Collector]
                public static partial void AddEverything(this Builder builder);
            }
            """;

        var result = RunGenerator(source);

        var generated = result.GeneratedSources.Single(s => s.HintName != AttributeHintName);
        var text = generated.SourceText.ToString();

        Assert.Equal("Demo.Registration.AddEverything.g.cs", generated.HintName);
        Assert.Contains("public static partial class Registration", text);
        Assert.Contains("public static partial void AddEverything(this global::Demo.Builder builder)", text);
        Assert.Contains("global::Demo.Extensions.AddFirst(builder);", text);
        Assert.Contains("global::Demo.Extensions.AddSecond(builder);", text);
        Assert.DoesNotContain("NotPicked", text);
        Assert.True(
            text.IndexOf("AddFirst", StringComparison.Ordinal) < text.IndexOf("AddSecond", StringComparison.Ordinal),
            "Calls must be ordered by method name.");

        Assert.Empty(result.GeneratorDiagnostics);
        AssertNoCompilationErrors(result.OutputCompilation);
    }

    [Fact]
    public void CollectorBody_IsGeneratedEvenWhenThereAreNoPickMeMethods()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static partial class Registration
            {
                [Collector]
                public static partial void AddEverything(this Builder builder);
            }
            """;

        var result = RunGenerator(source);

        var generated = result.GeneratedSources.Single(s => s.HintName != AttributeHintName);

        Assert.Contains("AddEverything", generated.SourceText.ToString());
        AssertNoCompilationErrors(result.OutputCompilation);
    }

    [Fact]
    public void ReportsError_WhenPickMeIsNotAnExtensionMethod()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static class Extensions
            {
                [PickMe]
                public static void Add(Builder builder) { }
            }

            public static partial class Registration
            {
                [Collector]
                public static partial void AddEverything(this Builder builder);
            }
            """;

        var result = RunGenerator(source);

        Assert.Contains(result.GeneratorDiagnostics, d => d.Id == "RCPCG001");
    }

    [Fact]
    public void ReportsError_WhenPickMeParameterDoesNotMatchCollectorParameter()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }
            public sealed class OtherBuilder { }

            public static class Extensions
            {
                [PickMe]
                public static void Add(this OtherBuilder builder) { }
            }

            public static partial class Registration
            {
                [Collector]
                public static partial void AddEverything(this Builder builder);
            }
            """;

        var result = RunGenerator(source);

        Assert.Contains(result.GeneratorDiagnostics, d => d.Id == "RCPCG002");
    }

    [Fact]
    public void ReportsError_WhenThereAreMultipleCollectors()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static class Extensions
            {
                [PickMe]
                public static void Add(this Builder builder) { }
            }

            public static partial class First
            {
                [Collector]
                public static partial void Collect(this Builder builder);
            }

            public static partial class Second
            {
                [Collector]
                public static partial void Collect(this Builder builder);
            }
            """;

        var result = RunGenerator(source);

        Assert.Contains(result.GeneratorDiagnostics, d => d.Id == "RCPCG003");
        Assert.DoesNotContain(result.GeneratedSources, s => s.HintName != AttributeHintName);
    }

    [Fact]
    public void ReportsError_WhenCollectorIsNotPartial()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static partial class Registration
            {
                [Collector]
                public static void AddEverything(this Builder builder) { }
            }
            """;

        var result = RunGenerator(source);

        Assert.Contains(result.GeneratorDiagnostics, d => d.Id == "RCPCG004");
    }

    [Fact]
    public void ReportsWarning_WhenPickMeHasNoCollector()
    {
        var source = """
            using RobotCodingPlatform.CodeGeneration;

            namespace Demo;

            public sealed class Builder { }

            public static class Extensions
            {
                [PickMe]
                public static void Add(this Builder builder) { }
            }
            """;

        var result = RunGenerator(source);

        var diagnostic = Assert.Single(result.GeneratorDiagnostics);
        Assert.Equal("RCPCG006", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
    }

    private static void AssertNoCompilationErrors(Compilation compilation)
    {
        var errors = compilation
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.True(
            errors.Length == 0,
            string.Join(Environment.NewLine, errors.Select(error => error.ToString())));
    }

    private static GeneratorResult RunGenerator(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));

        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            assemblyName: "GeneratorTests",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new CollectorGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        return new GeneratorResult(
            outputCompilation,
            diagnostics,
            driver.GetRunResult().Results.Single().GeneratedSources);
    }

    private sealed record GeneratorResult(
        Compilation OutputCompilation,
        ImmutableArray<Diagnostic> GeneratorDiagnostics,
        ImmutableArray<GeneratedSourceResult> GeneratedSources);
}
