namespace ArchSpec.Modeling.Core

open System

/// <summary>A dashflow contract violation surfaced past the syntax layer —
/// composite source composition, row-type resolution, or card materialization
/// (ADR-0126 §1.1). Distinct from ArchSpecParseException: the flow text parsed,
/// the model itself does not compose.</summary>
type ArchSpecFlowException(message: string) =
    inherit Exception(message)
