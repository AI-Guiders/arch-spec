

namespace ArchSpec.Compiler.Contract;

/// <summary>Plugin-aware parse options for compile/bootstrap.</summary>
public interface IReportParseOptionsSource
{
    ArchSpecParseOptions CreateOptions();
}
