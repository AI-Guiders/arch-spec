using ArchSpec.Execution.Authoring;
using ArchSpec.Modeling.Parse.Import;

namespace ArchSpec.Execution.Parsing;

/// <summary>Resolved diagram / presentation / transform / tooltip fragment of one unit file.</summary>
internal sealed record UnitFragment(
    DiagramDefinition? Diagram,
    PresentationBlock? Presentation,
    SeriesTransformBlock? SeriesTransform,
    IReadOnlyDictionary<string, TooltipDefinition>? Tooltips = null,
    InspectPresentation? Inspect = null);
