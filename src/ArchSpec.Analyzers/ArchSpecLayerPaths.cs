using System;

namespace ArchSpec.Analyzers;

/// <summary>Layer detection via LogicalPath-compatible normalization (ADR-0085 / GUIDERS-ADR-0050).</summary>
internal static class ArchSpecLayerPaths
{
    private const string ConnectorsPrefix = "connectors";
    private const string PublishingPrefix = "publishing";
    private const string ExecutionRuntimePrefix = "src/ArchSpec.Execution.Runtime";
    private const string ExecutionCompilationPrefix = "src/ArchSpec.Execution.Compilation";
    private const string CorePrefix = "src/ArchSpec.Core";
    private const string AbstractionsPrefix = "src/ArchSpec.Abstractions";
    private const string HostPrefix = "src/ArchSpec.Host";
    private const string AcquisitionDataPrefix = "src/ArchSpec.Abstractions/Data/Acquisition";

    /// <summary>Acquisition layer = every family allowed to touch a SQL client
    /// directly (ADR-0085): connectors (the read face) and publishing (the DDL
    /// write face, ADR-0125 §2).</summary>
    public static bool IsConnectorAcquisitionLayer(string? physicalPath) =>
        LogicalPathCompat.ContainsLayerSegment(physicalPath, ConnectorsPrefix)
        || LogicalPathCompat.ContainsLayerSegment(physicalPath, PublishingPrefix)
        || (physicalPath?.Contains("ArchSpec.Connector.", StringComparison.Ordinal) ?? false)
        || (physicalPath?.Contains("ArchSpec.Publishing.", StringComparison.Ordinal) ?? false);

    public static bool IsExecutionRuntimeLayer(string? physicalPath) =>
        LogicalPathCompat.ContainsLayerSegment(physicalPath, ExecutionRuntimePrefix);

    public static bool IsHostProject(string? physicalPath) =>
        LogicalPathCompat.ContainsLayerSegment(physicalPath, HostPrefix);

    public static bool IsUntypedRowBagForbiddenLayer(string? physicalPath) =>
        IsDataPlaneLayer(physicalPath)
        || (LogicalPathCompat.ContainsLayerSegment(physicalPath, AbstractionsPrefix)
            && !IsAcquisitionMaterializationLayer(physicalPath));

    public static bool IsTestProject(string? physicalPath) =>
        physicalPath?.Contains("/tests/", StringComparison.OrdinalIgnoreCase) == true
        || physicalPath?.Contains("\\tests\\", StringComparison.OrdinalIgnoreCase) == true;

    public static bool IsAcquisitionMaterializationLayer(string? physicalPath) =>
        IsConnectorAcquisitionLayer(physicalPath)
        || LogicalPathCompat.ContainsLayerSegment(physicalPath, AcquisitionDataPrefix);

    public static bool IsDataPlaneLayer(string? physicalPath)
    {
        if (IsTestProject(physicalPath) || IsAcquisitionMaterializationLayer(physicalPath))
        {
            return false;
        }

        return LogicalPathCompat.ContainsLayerSegment(physicalPath, ExecutionRuntimePrefix)
               || LogicalPathCompat.ContainsLayerSegment(physicalPath, ExecutionCompilationPrefix)
               || LogicalPathCompat.ContainsLayerSegment(physicalPath, CorePrefix)
               || IsHostProject(physicalPath)
               || LogicalPathCompat.ContainsLayerSegment(physicalPath, AbstractionsPrefix);
    }

    /// <summary>
    /// Enforces the "text only at input (Lexer) and output (Printer/Emitter)" invariant across
    /// the documentation, portal, admin, and markup compilation pipeline.
    /// </summary>
    public static bool IsTextBoundaryInvariantEnforcedFile(string? physicalPath)
    {
        if (string.IsNullOrWhiteSpace(physicalPath) || IsTestProject(physicalPath))
        {
            return false;
        }

        var norm = LogicalPathCompat.Normalize(physicalPath!);

        if (norm.EndsWith("/ArchSpecDocGenerator.cs", StringComparison.OrdinalIgnoreCase) ||
            norm.EndsWith("/ArchSpecDocMarkupCompiler.cs", StringComparison.OrdinalIgnoreCase) ||
            LogicalPathCompat.ContainsLayerSegment(norm, "src/ArchSpec.Execution.Compilation/Documentation"))
        {
            return true;
        }

        if (LogicalPathCompat.ContainsLayerSegment(norm, "src/ArchSpec.Portal") ||
            LogicalPathCompat.ContainsLayerSegment(norm, "src/ArchSpec.Admin") ||
            LogicalPathCompat.ContainsLayerSegment(norm, "plugins/portal") ||
            LogicalPathCompat.ContainsLayerSegment(norm, "plugins/admin"))
        {
            return true;
        }

        return false;
    }
}
