namespace ArchSpec.Compiler.Contract;

public enum ArchSpecDiagnosticSeverity
{
    Error,
    Warning,
    Information,
}

public sealed record ArchSpecDiagnostic(
    int Line,
    int Character,
    int EndLine,
    int EndCharacter,
    string Message,
    ArchSpecDiagnosticSeverity Severity = ArchSpecDiagnosticSeverity.Error);
