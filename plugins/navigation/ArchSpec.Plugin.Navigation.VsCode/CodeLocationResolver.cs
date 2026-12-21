using AIGuiders.Platform.Execution.LanguageIntelligence.Relations;
using ArchSpec.Abstractions.Navigation;

namespace ArchSpec.Plugin.Navigation.VsCode;

public sealed class CodeLocationResolver : ICodeLocationResolver
{
    public CodeLocation Resolve(string anchor, string? solutionOrRootPath)
    {
        if (!BracketResolveBoundary.TryParseToAxes(anchor, out var axes, out _)
            || string.IsNullOrWhiteSpace(axes.File))
        {
            return new CodeLocation(null, null, anchor);
        }

        var relFile = axes.File;
        string? absPath = null;
        if (Path.IsPathRooted(relFile))
        {
            absPath = Path.GetFullPath(relFile);
        }
        else if (!string.IsNullOrWhiteSpace(solutionOrRootPath))
        {
            var root = File.Exists(solutionOrRootPath)
                ? Path.GetDirectoryName(Path.GetFullPath(solutionOrRootPath))
                : Path.GetFullPath(solutionOrRootPath);
            if (!string.IsNullOrWhiteSpace(root))
            {
                var candidate = Path.GetFullPath(Path.Combine(root, relFile));
                if (File.Exists(candidate))
                    absPath = candidate;
            }
        }

        int? line = axes.LineStart;
        if (line is null && !string.IsNullOrWhiteSpace(absPath) && File.Exists(absPath))
        {
            var needle = !string.IsNullOrWhiteSpace(axes.TextNeedle) ? axes.TextNeedle : axes.MemberKey;
            if (!string.IsNullOrWhiteSpace(needle))
            {
                var lineNum = 0;
                foreach (var l in File.ReadLines(absPath))
                {
                    lineNum++;
                    if (l.Contains(needle, StringComparison.Ordinal))
                    {
                        line = lineNum;
                        break;
                    }
                }
            }
        }

        var fileName = Path.GetFileName(relFile);
        var display = !string.IsNullOrWhiteSpace(axes.MemberKey)
            ? $"{fileName} · {axes.MemberKey}"
            : fileName;
        return new CodeLocation(absPath, line, display);
    }
}
