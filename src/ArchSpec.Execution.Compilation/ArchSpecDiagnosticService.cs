using ArchSpec.Execution.Parsing;
using ArchSpec.Execution.Runtime;
using FsharpDocument = ArchSpec.Modeling.Parse.Document;


using ArchSpec.Compiler.Contract;

namespace ArchSpec.Execution.Compilation;

public static class ArchSpecDiagnosticService
{
    public static IReadOnlyList<ArchSpecDiagnostic> ValidateFile(
        string path,
        string? specDirectory = null,
        ArchSpecParseOptions? parseOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        parseOptions ??= ArchSpecParseOptions.Editor;
        if (!File.Exists(path))
        {
            return
            [
                new ArchSpecDiagnostic(0, 0, 0, 1, $"File not found: {path}"),
            ];
        }

        var text = File.ReadAllText(path);
        var directory = specDirectory ?? ArchSpec.Modeling.Parse.Project.ArchSpecProjectLocator.resolveProjectRoot(path);
        return ValidateText(text, path, directory, parseOptions);
    }

    public static IReadOnlyList<ArchSpecDiagnostic> ValidateText(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions? parseOptions = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(specDirectory);
        parseOptions ??= ArchSpecParseOptions.Editor;
        specDirectory = ArchSpec.Modeling.Parse.Project.ArchSpecProjectLocator.resolveProjectRoot(specDirectory);

        try
        {
            return ValidateByFileKind(text, filePath, specDirectory, parseOptions);
        }
        catch (ArchSpecParseException ex)
        {
            return [TextPositions.ToDiagnostic(text, ex.Message, ex.SourceOffset)];
        }
        catch (ArchSpec.Modeling.Core.ArchSpecParseException ex)
        {
            return [TextPositions.ToDiagnostic(text, ex.Message, ex.SourceOffset)];
        }
        catch (FileNotFoundException ex)
        {
            return [MissingFileDiagnostic(text, ex)];
        }
        catch (DirectoryNotFoundException ex)
        {
            return [MissingFileDiagnostic(text, ex)];
        }
        catch (Exception ex)
        {
            return [new ArchSpecDiagnostic(0, 0, 0, 1, ex.Message)];
        }
    }

    /// <summary>Missing asset: keep the loader's own message and point at the file name when the text mentions it.</summary>
    private static ArchSpecDiagnostic MissingFileDiagnostic(string text, Exception ex)
    {
        var missingPath = ex is FileNotFoundException fnf && !string.IsNullOrWhiteSpace(fnf.FileName)
            ? fnf.FileName
            : null;

        int? offset = null;
        if (!string.IsNullOrWhiteSpace(missingPath))
        {
            var name = Path.GetFileName(missingPath.TrimEnd('"', '\''));
            if (!string.IsNullOrWhiteSpace(name))
            {
                var idx = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    offset = idx;
                }
            }
        }

        return TextPositions.ToDiagnostic(text, ex.Message, offset);
    }

    public delegate IReadOnlyList<ArchSpecDiagnostic> UnitValidatorContributor(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, UnitValidatorContributor> UnitValidators =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["types"] = ValidateTypesUnit,
            ["flow"] = ValidateFlowUnit,
            ["catalog"] = LintCatalog,
            ["dashboard"] = ValidateAssembledRoot,
            ["section"] = ValidateTabAssembled,
        };

    public static void RegisterUnitValidator(string unitKind, UnitValidatorContributor validator)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitKind);
        ArgumentNullException.ThrowIfNull(validator);
        UnitValidators[unitKind.Trim()] = validator;
    }

    private static IReadOnlyList<ArchSpecDiagnostic> CollectSurfaceRuleDiagnostics(string text)
    {
        var tree = ArchSpec.Modeling.Parse.Syntax.ArchSpecSurfaceSyntax.parse(text);
        var findings = ArchSpec.Modeling.Parse.Syntax.ArchSpecRuleChecks.evaluateAll(tree.Root);
        if (findings.Length == 0)
        {
            return [];
        }

        var result = new List<ArchSpecDiagnostic>(findings.Length);
        foreach (var finding in findings)
        {
            var diag = TextPositions.ToDiagnostic(text, finding.Message, finding.Span.Start);
            var sev = finding.Severity == ArchSpec.Modeling.Core.ArchSpecDiagnosticSeverity.Warning
                ? ArchSpecDiagnosticSeverity.Warning
                : finding.Severity == ArchSpec.Modeling.Core.ArchSpecDiagnosticSeverity.Information
                    ? ArchSpecDiagnosticSeverity.Information
                    : ArchSpecDiagnosticSeverity.Error;
            result.Add(diag with { Severity = sev });
        }

        return result;
    }

    private static IReadOnlyList<ArchSpecDiagnostic> ValidateTypesUnit(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        var surfaceDiags = CollectSurfaceRuleDiagnostics(text);
        if (surfaceDiags.Any(d => d.Severity == ArchSpecDiagnosticSeverity.Error))
        {
            return surfaceDiags;
        }

        _ = ArchSpec.Modeling.Parse.Types.TypeProjector.parseTypesModule(text);
        return surfaceDiags;
    }

    private static IReadOnlyList<ArchSpecDiagnostic> ValidateFlowUnit(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        var surfaceDiags = CollectSurfaceRuleDiagnostics(text);
        if (surfaceDiags.Any(d => d.Severity == ArchSpecDiagnosticSeverity.Error))
        {
            return surfaceDiags;
        }

        var corpus = ArchSpecCompilerServicesHost.GetCorpus(specDirectory);
        var typeCatalog = corpus.GetTypeCatalog();
        var flowModule = ArchSpec.Modeling.Parse.DataFlow.DataFlowProjector.parseModuleWithDefaults(
            text,
            typeCatalog,
            Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.DataFlow.DataFlowProviderBinding>.Some(
                ArchSpec.Modeling.Parse.DataFlow.DataFlowProviderBinding.Infer),
            "utc");

        if (flowModule.Diagnostics.Length == 0)
        {
            return surfaceDiags;
        }

        var result = new List<ArchSpecDiagnostic>(surfaceDiags);
        foreach (var flowDiag in flowModule.Diagnostics)
        {
            int? offset = null;
            if (Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Core.FlowEdge>.get_IsSome(flowDiag.Edge))
            {
                var edge = flowDiag.Edge.Value;
                var idx = text.IndexOf(edge.To.NodeId, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    offset = idx;
                }
            }

            result.Add(TextPositions.ToDiagnostic(text, $"[{flowDiag.Code}] {flowDiag.Message}", offset));
        }

        return result;
    }

    /// <summary>
    /// A `.as` file is routed by the kind in its module header through the extensible
    /// <see cref="UnitValidators"/> contributor table or the unified <see cref="ArchSpec.Modeling.Parse.UnitProjector"/>.
    /// </summary>
    private static IReadOnlyList<ArchSpecDiagnostic> ValidateByFileKind(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        if (!Path.GetExtension(filePath).Equals(".as", StringComparison.OrdinalIgnoreCase))
        {
            return
            [
                new ArchSpecDiagnostic(0, 0, 0, 1,
                    $"'{Path.GetFileName(filePath)}' is not a .as unit — legacy document formats are retired."),
            ];
        }

        ArchSpec.Modeling.Parse.Document.UnitImport.ensureBuiltinUnitsRegistered();
        var (unitKind, _) = FsharpDocument.UnitSource.tryKindAndId(text);

        if (!string.IsNullOrWhiteSpace(unitKind))
        {
            var trimmedKind = unitKind.Trim();
            if (UnitValidators.TryGetValue(trimmedKind, out var validator))
            {
                return validator(text, filePath, specDirectory, parseOptions);
            }

            if (Microsoft.FSharp.Core.FSharpOption<ArchSpec.Modeling.Parse.UnitPluginDescriptor>.get_IsSome(
                    ArchSpec.Modeling.Parse.UnitProjector.tryResolve(trimmedKind)))
            {
                var surfaceDiags = CollectSurfaceRuleDiagnostics(text);
                if (surfaceDiags.Any(d => d.Severity == ArchSpecDiagnosticSeverity.Error))
                {
                    return surfaceDiags;
                }

                var specDirOpt = string.IsNullOrWhiteSpace(specDirectory)
                    ? Microsoft.FSharp.Core.FSharpOption<string>.None
                    : Microsoft.FSharp.Core.FSharpOption<string>.Some(specDirectory);
                _ = ArchSpec.Modeling.Parse.UnitProjector.project(text, specDirOpt);
                return surfaceDiags;
            }
        }

        return
        [
            new ArchSpecDiagnostic(0, 0, 0, 1, string.IsNullOrWhiteSpace(unitKind)
                ? "No module header — a .as unit starts with 'module <kind> <id>'."
                : $"Unknown module kind '{unitKind}'."),
        ];
    }

    /// <summary>
    /// A root (dashboard) is validated the way the runtime assembles it: tab modules merged in,
    /// then the graph validation over the assembled document. The saved state rides the
    /// assembled-corpus cache; unsaved edits ride the request text (tabs read from disk).
    /// </summary>
    private static IReadOnlyList<ArchSpecDiagnostic> ValidateAssembledRoot(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        var corpus = ArchSpecCompilerServicesHost.GetCorpus(specDirectory);

        if (corpus.TryGetMemberText(filePath, out var diskText)
            && string.Equals(text, diskText, StringComparison.Ordinal))
        {
            // Saved state: the cached assembled root (one compile per corpus revision).
            if (!corpus.TryGetAssembledRoot(filePath, out var document, out var error, out var errorOffset))
                return [TextPositions.ToDiagnostic(text, error, errorOffset)];

            return GraphDiagnostics(document);
        }

        // Unsaved edits in this buffer: assemble from the request text, merge included.
        try
        {
            var document = ArchSpecParser.Parse(text, specDirectory, corpus.AssembledOptions);
            return GraphDiagnostics(document);
        }
        catch (Exception ex) when (ex is not ArchSpecParseException)
        {
            return [new ArchSpecDiagnostic(0, 0, 0, 1, ex.Message)];
        }
    }

    /// <summary>
    /// A tab is validated the way the runtime runs it: assembled by each importing root.
    /// The tab's slice of the assembled graph validation is attributed through the graph's own
    /// edges — the tab entry (ModulePath) and its card ids. An orphan tab (no importing root)
    /// keeps the standalone composition as the fallback, plus a dead-code warning.
    /// </summary>
    private static IReadOnlyList<ArchSpecDiagnostic> ValidateTabAssembled(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        var tabNamespace = ArchSpecCompilerServicesHost.OptionValue(FsharpDocument.UnitSource.namespaceOf(text));
        if (string.IsNullOrWhiteSpace(tabNamespace))
        {
            // No namespace: nobody can import it — standalone composition.
            return ValidateStandalone(text, filePath, specDirectory, parseOptions);
        }

        var corpus = ArchSpecCompilerServicesHost.GetCorpus(specDirectory);

        // Unsaved edits: the assembled view applies to the saved state; the live text
        // keeps the standalone feedback until flushed.
        if (!corpus.TryGetMemberText(filePath, out var diskText)
            || !string.Equals(text, diskText, StringComparison.Ordinal))
        {
            return ValidateStandalone(text, filePath, specDirectory, parseOptions);
        }

        var roots = corpus.ImportingRoots(tabNamespace);
        if (roots.Count == 0)
        {
            var diagnostics = ValidateStandalone(text, filePath, specDirectory, parseOptions).ToList();
            diagnostics.Add(new ArchSpecDiagnostic(
                0, 0, 0, 1,
                $"Tab is not imported by any root — standalone validation only. Import it: import sections from {tabNamespace} in a dashboard.",
                ArchSpecDiagnosticSeverity.Warning));
            return diagnostics;
        }

        var tabPath = Path.GetFullPath(filePath);
        var result = new List<ArchSpecDiagnostic>();
        var assembledByAnyRoot = false;

        foreach (var root in roots)
        {
            if (!corpus.TryGetAssembledRoot(root, out var document, out var rootError, out _))
            {
                // The root fails to assemble — the message names the module it concerns.
                result.Add(new ArchSpecDiagnostic(0, 0, 0, 1, $"{Path.GetFileName(root)}: {rootError}"));
                continue;
            }

            // The graph's tab→file edge: does this root assemble our file?
            var tabEntry = document.Tabs.FirstOrDefault(tab =>
            {
                var modulePath = ArchSpecCompilerServicesHost.OptionValue(tab.ModulePath);
                return modulePath is not null
                    && string.Equals(
                        Path.GetFullPath(modulePath.Trim()),
                        tabPath,
                        StringComparison.OrdinalIgnoreCase);
            });
            if (tabEntry is null)
            {
                // Imports the namespace but resolved to another file (shadow) — not us.
                continue;
            }

            assembledByAnyRoot = true;
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { tabEntry.Id };
            foreach (var cardId in tabEntry.CardIds)
            {
                ids.Add(cardId);
            }

            foreach (var message in DashboardValidationCollector.Collect(document))
            {
                if (MentionsId(message, ids))
                {
                    result.Add(new ArchSpecDiagnostic(0, 0, 0, 1, message));
                }
            }

            var tabFindings = ResolutionLint.Analyze(document)
                .Where(finding => MentionsId(finding.FormatMessage(), ids))
                .ToArray();
            result.AddRange(ToDiagnostics(tabFindings));
        }

        if (!assembledByAnyRoot && result.Count == 0)
        {
            // Shadowed everywhere — nobody assembled us; standalone as fallback.
            return ValidateStandalone(text, filePath, specDirectory, parseOptions);
        }

        return result;
    }

    /// <summary>Graph validation over an assembled document: the analyzer chain + resolution lint.</summary>
    private static IReadOnlyList<ArchSpecDiagnostic> GraphDiagnostics(FsharpDocument.DashboardDocument document)
    {
        var diagnostics = new List<ArchSpecDiagnostic>();
        foreach (var message in DashboardValidationCollector.Collect(document))
        {
            diagnostics.Add(new ArchSpecDiagnostic(0, 0, 0, 1, message));
        }

        diagnostics.AddRange(ToDiagnostics(ResolutionLint.Analyze(document)));
        return diagnostics;
    }

    /// <summary>
    /// Standalone composition as the fallback view (orphan tabs, unsaved live text, no
    /// namespace). Self-contained: the standalone parse failures return as diagnostics,
    /// not exceptions — callers may append their own notes to the result.
    /// </summary>
    private static IReadOnlyList<ArchSpecDiagnostic> ValidateStandalone(
        string text,
        string filePath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        try
        {
            var document = ArchSpecParser.Parse(text, specDirectory, parseOptions);
            return ToDiagnostics(ResolutionLint.Analyze(document));
        }
        catch (ArchSpecParseException ex)
        {
            return [TextPositions.ToDiagnostic(text, ex.Message, ex.SourceOffset)];
        }
        catch (ArchSpec.Modeling.Core.ArchSpecParseException ex)
        {
            return [TextPositions.ToDiagnostic(text, ex.Message, ex.SourceOffset)];
        }
        catch (FileNotFoundException ex)
        {
            return [MissingFileDiagnostic(text, ex)];
        }
        catch (DirectoryNotFoundException ex)
        {
            return [MissingFileDiagnostic(text, ex)];
        }
        catch (Exception ex)
        {
            return [new ArchSpecDiagnostic(0, 0, 0, 1, ex.Message)];
        }
    }

    /// <summary>Messages quote ids in single quotes ('users', 'app_users') — quoted match avoids prefix hits.</summary>
    private static bool MentionsId(string message, IReadOnlySet<string> ids) =>
        ids.Any(id => message.Contains($"'{id}'", StringComparison.Ordinal));

    private static IReadOnlyList<ArchSpecDiagnostic> LintCatalog(
        string text,
        string catalogPath,
        string specDirectory,
        ArchSpecParseOptions parseOptions)
    {
        var catalog = CatalogReader.Parse(text);
        var result = new List<ArchSpecDiagnostic>();
        foreach (var entry in catalog.Entries)
        {
            var specPath = CatalogReader.ResolveEntrySpecPath(catalogPath, entry.DashspecPath);
            var specDirectoryForEntry = Path.GetDirectoryName(specPath)!;
            var specText = File.ReadAllText(specPath);
            var (unitKind, _) = FsharpDocument.UnitSource.tryKindAndId(specText);

            if (!string.Equals(unitKind, "dashboard", StringComparison.OrdinalIgnoreCase))
            {
                // Non-dashboard entries (sections, legacy documents): full per-file kind
                // routing — sections validate assembled by their importing roots.
                result.AddRange(ValidateText(specText, specPath, specDirectoryForEntry, parseOptions));
                continue;
            }

            // Dashboard entries validate the way the runtime assembles them: imports merged,
            // root filters visible to section cards. The naive standalone parse used to fire
            // false "bind references unknown filter" errors on cards imported from sections.
            var corpus = ArchSpecCompilerServicesHost.GetCorpus(specDirectoryForEntry);
            if (corpus.TryGetMemberText(specPath, out var diskText)
                && string.Equals(specText, diskText, StringComparison.Ordinal))
            {
                if (!corpus.TryGetAssembledRoot(specPath, out var assembled, out var error, out _))
                {
                    result.Add(new ArchSpecDiagnostic(0, 0, 0, 1, $"{Path.GetFileName(specPath)}: {error}"));
                    continue;
                }

                AddAssembledCatalogFindings(result, assembled, entry);
            }
            else
            {
                try
                {
                    var assembled = ArchSpecParser.Parse(specText, specDirectoryForEntry, corpus.AssembledOptions);
                    AddAssembledCatalogFindings(result, assembled, entry);
                }
                catch (ArchSpecParseException ex)
                {
                    result.Add(TextPositions.ToDiagnostic(specText, ex.Message, ex.SourceOffset));
                }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
                {
                    result.Add(MissingFileDiagnostic(specText, ex));
                }
                catch (Exception ex)
                {
                    result.Add(new ArchSpecDiagnostic(0, 0, 0, 1, ex.Message));
                }
            }
        }

        return result;
    }

    /// <summary>Graph validation + entry-context resolution lint over an assembled root.</summary>
    private static void AddAssembledCatalogFindings(
        List<ArchSpecDiagnostic> result,
        FsharpDocument.DashboardDocument document,
        CatalogEntryDefinition entry)
    {
        foreach (var message in DashboardValidationCollector.Collect(document))
        {
            result.Add(new ArchSpecDiagnostic(0, 0, 0, 1, message));
        }

        result.AddRange(ToDiagnostics(ResolutionLint.Analyze(document, entry)));
    }

    private static IReadOnlyList<ArchSpecDiagnostic> ToDiagnostics(IReadOnlyList<ResolutionLintFinding> findings)
    {
        if (findings.Count == 0)
        {
            return [];
        }

        return findings
            .Select(finding => new ArchSpecDiagnostic(
                0,
                0,
                0,
                1,
                finding.FormatMessage(),
                finding.Severity == ResolutionLintSeverity.Information
                    ? ArchSpecDiagnosticSeverity.Information
                    : ArchSpecDiagnosticSeverity.Warning))
            .ToList();
    }
}
