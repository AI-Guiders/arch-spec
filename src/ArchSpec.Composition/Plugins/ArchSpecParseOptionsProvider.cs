using ArchSpec.Execution.Runtime;
using ArchSpec.Compiler.Contract;

namespace ArchSpec.Composition.Plugins;

public sealed class ArchSpecParseOptionsProvider(ArchSpecContributorRegistry registry)
{
    public ArchSpecParseOptions CreateOptions()
    {
        var knownPresentationProperties = registry.PresentationProperties.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (registry.EmbeddedUnits.Count > 0)
        {
            foreach (var (_, content) in registry.EmbeddedUnits)
            {
                var tree = ArchSpec.Modeling.Parse.Syntax.ArchSpecSurfaceSyntax.parse(content);
                foreach (var node in ArchSpec.Modeling.Parse.Syntax.ArchSpecAst.descendants(tree.Root))
                {
                    if (node is ArchSpec.Modeling.Parse.Syntax.ArchSpecAstNode.PropertyAssignment { Item: var prop } &&
                        !prop.KeyPath.IsQualified &&
                        !string.IsNullOrWhiteSpace(prop.Key))
                    {
                        knownPresentationProperties.Add(prop.Key);
                    }
                }
            }

            ArchSpec.Modeling.Parse.Document.UnitSource.registerEmbeddedUnits(
                registry.EmbeddedUnits.Select(x => System.Tuple.Create(x.LogicalPath, x.Content)));
        }

        var options = new ArchSpecParseOptions
        {
            ExtensionBlockKeywords = registry.ExtensionBlockKeywords,
            ExtensionBlockPluginIds = registry.ExtensionBlocks.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.PluginId,
                StringComparer.OrdinalIgnoreCase),
            PhraseTemplates = registry.PhraseTemplates,
            KnownActionHandlers = registry.ActionHandlers.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase),
            KnownInteractionHandlers = registry.InteractionHandlers.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase),
            KnownClickSources = registry.ClickSources.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase),
            KnownPresentationProperties = knownPresentationProperties,
        };

        if (options.KnownPresentationProperties.Count > 0)
        {
            ArchSpec.Modeling.Parse.PropertySchemas.registerPresentationProperties(options.KnownPresentationProperties);
        }

        foreach (var diagramKind in registry.DiagramKinds.Values)
        {
            ArchSpec.Modeling.Parse.Diagram.DiagramKindRegistry.registerPluginKind(
                diagramKind.KindId,
                diagramKind.DataFamily,
                diagramKind.SupportsTopLimit,
                diagramKind.BindingProperties);
        }

        foreach (var ruleChecker in registry.RuleCheckers.Values)
        {
            DashboardValidationCollector.RegisterChecker(
                ruleChecker.CheckerId,
                (doc, errors) =>
                {
                    try
                    {
                        ruleChecker.Validate(doc);
                    }
                    catch (Exception ex)
                    {
                        errors.Add(ex.Message);
                    }
                });
        }

        foreach (var unitKind in registry.UnitKinds.Values)
        {
            ArchSpec.Modeling.Parse.UnitProjector.registerCustomProjector(
                unitKind.KindKeyword,
                Microsoft.FSharp.Core.FSharpFunc<ArchSpec.Modeling.Parse.UnitGrammar.UnitEnvelope, object>.FromConverter(
                    env => unitKind.Project(env.Id, null)));
        }

        return options;
    }
}
