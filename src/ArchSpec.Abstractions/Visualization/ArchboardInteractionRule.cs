namespace ArchSpec.Abstractions.Visualization;

public sealed record ArchboardInteractionRule(
    string Trigger,
    string Target,
    string Action);
