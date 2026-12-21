namespace ArchSpec.Abstractions.Navigation;

public sealed record CodeNavigationRequest(
    string FilePath,
    int? Line = null,
    int? Column = null,
    string? SolutionOrRootPath = null);

public sealed record CodeNavigationResult(
    bool Succeeded,
    string? Error = null);

public sealed record CodeLocation(
    string? AbsoluteFilePath,
    int? Line,
    string DisplayLocation);

public interface ICodeLocationResolver
{
    CodeLocation Resolve(string anchor, string? solutionOrRootPath);
}

public interface ICodeNavigator
{
    string Id { get; }
    string DisplayName { get; }
    Task<CodeNavigationResult> OpenAsync(CodeNavigationRequest request, CancellationToken ct = default);
}
