

namespace ArchSpec.Execution.Runtime;

internal static class ToolbarAnalyzer
{
    public static void Validate(DashboardDocument document)
    {
        var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var filter in document.Filters)
        {
            if (string.IsNullOrWhiteSpace(filter.LayoutRef?.Value))
            {
                continue;
            }

            if (!refs.Add(filter.LayoutRef.Value))
            {
                throw new ArchSpecParseException(
                    $"Duplicate filter ref '{filter.LayoutRef}'.");
            }
        }
    }
}
