using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace RobotCodingPlatform.CodeGeneration;

/// <summary>
/// Value-equatable location, so the incremental pipeline can cache models.
/// </summary>
internal readonly record struct LocationInfo(string? FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    public static LocationInfo From(Location? location)
    {
        if (location?.SourceTree is null)
        {
            return default;
        }

        return new LocationInfo(
            location.SourceTree.FilePath,
            location.SourceSpan,
            location.GetLineSpan().Span);
    }

    public Location ToLocation() =>
        FilePath is null ? Location.None : Location.Create(FilePath, TextSpan, LineSpan);
}

internal sealed record PickMeCandidate(
    string ContainingTypeDisplay,
    string ContainingTypeName,
    string MethodName,
    string Namespace,
    string TypeName,
    string TypeAccessibility,
    bool IsValid,
    string ParameterTypeDisplay,
    LocationInfo Location);

internal sealed record CollectorCandidate(
    string ContainingTypeDisplay,
    string ContainingTypeName,
    string Namespace,
    string TypeName,
    string TypeAccessibility,
    string MethodName,
    string MethodAccessibility,
    string ParameterName,
    string ParameterTypeDisplay,
    bool IsNested,
    bool IsValid,
    string? InvalidReason,
    LocationInfo Location);
