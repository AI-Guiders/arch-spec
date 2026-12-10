using AIGuiders.Platform.Modeling.Language.Parse.Core;
using AIGuiders.Platform.Modeling.Language.Parse.Document;

namespace ArchSpec.Architecture;

public readonly record struct LayerId : IEquatable<LayerId>
{
    public string Value { get; }

    public LayerId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public bool Equals(LayerId other) =>
        StringComparer.OrdinalIgnoreCase.Equals(Value, other.Value);

    public override int GetHashCode() =>
        StringComparer.OrdinalIgnoreCase.GetHashCode(Value ?? "");

    public override string ToString() => Value ?? "";
}

public enum LayerKind
{
    Assembly,
    Namespace,
    External,
    Api,
}

public enum Allowance
{
    Allow,
    Deny,
}

public enum ColorByAxis
{
    Role,
    Kind,
    Group,
    Layer,
}

public sealed record ColorsPolicy(
    ColorByAxis By = ColorByAxis.Role,
    string? PaletteId = null);

public sealed record NodeStyle(
    string ClassId,
    string Fill,
    string Stroke,
    string Color,
    string LegendLabel);

public sealed record LayerDef(
    LayerId Id,
    LayerKind Kind,
    string[] Patterns,
    string? Group = null,
    string? Role = null);

public sealed record ArchEdgeRule(
    LayerId From,
    LayerId To,
    Allowance Kind,
    string? DocComment);

public sealed record ArchitectureSpec(
    string Name,
    string? Namespace,
    IReadOnlyList<LayerDef> Layers,
    IReadOnlyList<ArchEdgeRule> AllowRules,
    IReadOnlyList<ArchEdgeRule> DenyRules,
    Allowance DefaultPolicy,
    IReadOnlyList<LayerId> NoCycles,
    IReadOnlyList<CompiledUnitDiagnostic> Diagnostics,
    IReadOnlyDictionary<LayerId, string>? LayerDescriptions = null,
    ColorsPolicy? Colors = null,
    IReadOnlyDictionary<string, string>? PaletteColors = null,
    IReadOnlyDictionary<string, string>? LegendTexts = null)
{
    public bool HasErrors =>
        Diagnostics.Any(d => d.Diagnostic.Severity == LanguageDiagnosticSeverity.Error);
}
