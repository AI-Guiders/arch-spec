using AIGuiders.Platform.Execution.LanguageIntelligence.Relations;
using AIGuiders.Platform.Modeling.LanguageIntelligence.Relations;
using AIGuiders.Platform.Modeling.Notations.Bracket;
using AIGuiders.Platform.Modeling.Paths;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.FSharp.Collections;
using Microsoft.FSharp.Core;

namespace ArchSpec.Architecture.Engines.Roslyn;

internal sealed class DependencySyntaxWalker(
    SemanticModel model,
    string relPath,
    List<SymbolDependency> deps,
    HashSet<(string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing)> seen) : CSharpSyntaxWalker
{
    private readonly DocumentRef _docRef = DocumentRef.NewFile(LogicalPath.Create(relPath));
    private readonly Stack<string> _memberStack = new();

    public override void VisitMethodDeclaration(MethodDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitMethodDeclaration(node));

    public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitConstructorDeclaration(node));

    public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitPropertyDeclaration(node));

    public override void VisitFieldDeclaration(FieldDeclarationSyntax node) =>
        WithMember(node.Declaration.Variables.FirstOrDefault()?.Identifier.Text ?? "", () => base.VisitFieldDeclaration(node));

    public override void VisitClassDeclaration(ClassDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitClassDeclaration(node));

    public override void VisitRecordDeclaration(RecordDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitRecordDeclaration(node));

    public override void VisitStructDeclaration(StructDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitStructDeclaration(node));

    public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) =>
        WithMember(node.Identifier.Text, () => base.VisitInterfaceDeclaration(node));

    public override void VisitUsingDirective(UsingDirectiveSyntax node)
    {
        if (node.Name is not null)
        {
            var info = model.GetSymbolInfo(node.Name);
            var sym = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
            RecordSymbol(sym, node, isUsing: true, fallbackName: node.Name.ToString());
        }
        base.VisitUsingDirective(node);
    }

    public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
    {
        var info = model.GetSymbolInfo(node);
        var sym = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
        if (sym is not null)
            RecordSymbol(sym, node, isUsing: false);
        base.VisitMemberAccessExpression(node);
    }

    public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        var typeSym = model.GetTypeInfo(node).Type;
        if (typeSym is not null)
            RecordSymbol(typeSym, node, isUsing: false);
        base.VisitObjectCreationExpression(node);
    }

    public override void VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax node)
    {
        var typeSym = model.GetTypeInfo(node).Type;
        if (typeSym is not null)
            RecordSymbol(typeSym, node, isUsing: false);
        base.VisitImplicitObjectCreationExpression(node);
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node) => VisitTopTypeSyntax(node);
    public override void VisitGenericName(GenericNameSyntax node) { VisitTopTypeSyntax(node); base.VisitGenericName(node); }
    public override void VisitQualifiedName(QualifiedNameSyntax node) { VisitTopTypeSyntax(node); base.VisitQualifiedName(node); }

    private void VisitTopTypeSyntax(TypeSyntax ts)
    {
        if (ts.Parent is TypeSyntax or MemberAccessExpressionSyntax or UsingDirectiveSyntax or QualifiedCrefSyntax)
            return;

        var typeSym = model.GetTypeInfo(ts).Type ?? model.GetSymbolInfo(ts).Symbol as ITypeSymbol;
        if (typeSym is not null)
            RecordSymbol(typeSym, ts, isUsing: false);
    }

    private void WithMember(string memberName, Action visit)
    {
        var pushed = !string.IsNullOrWhiteSpace(memberName);
        if (pushed)
            _memberStack.Push(memberName);
        try { visit(); }
        finally { if (pushed) _memberStack.Pop(); }
    }

    private void RecordSymbol(ISymbol? symbol, SyntaxNode node, bool isUsing, string? fallbackName = null)
    {
        var memberName = _memberStack.Count > 0 ? _memberStack.Peek() : "";
        var needle = RoslynSymbolHelpers.SanitizeAnchorNeedle(node.ToString());
        var codeEditSpec = BuildCodeEditSpec(_docRef, memberName, needle);

        if (symbol is ITypeSymbol typeSym)
        {
            foreach (var expanded in RoslynSymbolHelpers.ExpandTypeSymbols(typeSym))
            {
                if (expanded is IErrorTypeSymbol)
                {
                    var errFull = expanded.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                        .Replace("global::", "", StringComparison.Ordinal);
                    var errNs = expanded.ContainingNamespace is { IsGlobalNamespace: false } eNs
                        ? eNs.ToDisplayString()
                        : null;
                    if (seen.Add((relPath, memberName, needle, null, errFull, isUsing)))
                        deps.Add(new SymbolDependency(null, errNs, errFull, isUsing, codeEditSpec, errFull));
                    continue;
                }

                if (expanded.SpecialType != SpecialType.None && expanded.ContainingNamespace?.ToDisplayString() != "System")
                    continue;

                var asmName = expanded.ContainingAssembly?.Name;
                var nsName = expanded.ContainingNamespace is { IsGlobalNamespace: false } ns
                    ? ns.ToDisplayString()
                    : null;
                var fullName = expanded.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);

                if (seen.Add((relPath, memberName, needle, asmName, fullName, isUsing)))
                    deps.Add(new SymbolDependency(asmName, nsName, fullName, isUsing, codeEditSpec, fullName));
            }
            return;
        }

        if (symbol is INamespaceSymbol nsSym && !nsSym.IsGlobalNamespace)
        {
            var nsText = nsSym.ToDisplayString();
            if (seen.Add((relPath, memberName, needle, null, nsText, isUsing)))
                deps.Add(new SymbolDependency(null, nsText, nsText, isUsing, codeEditSpec, nsText));
            return;
        }

        if (symbol is { ContainingType: not null } memberSym)
        {
            RecordSymbol(memberSym.ContainingType, node, isUsing);
            return;
        }

        if (!string.IsNullOrWhiteSpace(fallbackName) && seen.Add((relPath, memberName, needle, null, fallbackName, isUsing)))
            deps.Add(new SymbolDependency(null, fallbackName, fallbackName, isUsing, codeEditSpec, fallbackName));
    }

    internal static RelationSpec BuildCodeEditSpec(DocumentRef docRef, string memberName, string? needle, int? lineStart = null, int? lineEnd = null)
    {
        var container = CodeEditWireEncoding.appendEditorHints(
            ListModule.Empty<string>(),
            FSharpOption<string>.None,
            string.IsNullOrWhiteSpace(needle) ? FSharpOption<string>.None : FSharpOption<string>.Some(needle));

        if (lineStart is > 0)
        {
            container = CodeEditWireEncoding.appendHints(
                container,
                FSharpOption<string>.None,
                FSharpOption<int>.None,
                FSharpOption<int>.Some(lineStart.Value),
                lineEnd is > 0 ? FSharpOption<int>.Some(lineEnd.Value) : FSharpOption<int>.None);
        }

        var symbolRef = new SymbolRef(container, memberName, FSharpOption<int>.None);
        return RelationSpec.NewCodeEdit(CodeTarget.NewSymbol(docRef, symbolRef));
    }
}

internal static class RoslynSymbolHelpers
{
    public static void CollectDeclaredTypes(INamespaceSymbol ns, List<INamedTypeSymbol> sink)
    {
        foreach (var t in ns.GetTypeMembers())
        {
            sink.Add(t);
            CollectNestedTypes(t, sink);
        }

        foreach (var child in ns.GetNamespaceMembers())
            CollectDeclaredTypes(child, sink);
    }

    private static void CollectNestedTypes(INamedTypeSymbol type, List<INamedTypeSymbol> sink)
    {
        foreach (var nested in type.GetTypeMembers())
        {
            sink.Add(nested);
            CollectNestedTypes(nested, sink);
        }
    }

    public static ViolationWitness BuildProjectXmlWitness(
        string? projectPath,
        string fallbackName,
        string? repoRoot,
        string element,
        string item)
    {
        var rawPath = string.IsNullOrWhiteSpace(projectPath) ? fallbackName : projectPath;
        var relPath = NormalizeAnchorFilePath(rawPath, repoRoot);
        var fallback = $"[Kind:CodeEdit; File:{relPath}; Element:{element}; Text:{SanitizeAnchorNeedle(item)}]";
        return new ViolationWitness(fallbackName, item, FallbackLocation: fallback);
    }

    public static string NormalizeAnchorFilePath(string rawPath, string? repoRoot)
    {
        if (!string.IsNullOrWhiteSpace(repoRoot))
        {
            try
            {
                var fullRoot = Path.GetFullPath(repoRoot);
                var fullFile = Path.GetFullPath(rawPath);
                if (fullFile.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                    return Path.GetRelativePath(fullRoot, fullFile).Replace('\\', '/');
            }
            catch
            {
                // Ignore synthetic non-filesystem paths (e.g. inline tests).
            }
        }

        return rawPath.Replace('\\', '/');
    }

    public static string SanitizeAnchorNeedle(string raw)
    {
        var sanitized = RelationWireBoundary.SanitizeTextNeedle(raw);
        var bracketIdx = sanitized.IndexOfAny(['[', ']']);
        if (bracketIdx > 0)
            sanitized = sanitized[..bracketIdx];
        else if (bracketIdx == 0)
            sanitized = sanitized.Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal);

        if (sanitized.Length > 64)
            sanitized = sanitized[..64];

        return sanitized.Trim();
    }

    public static IEnumerable<ITypeSymbol> ExpandTypeSymbols(ITypeSymbol type)
    {
        switch (type)
        {
            case IArrayTypeSymbol arr:
                foreach (var inner in ExpandTypeSymbols(arr.ElementType))
                    yield return inner;
                yield break;
            case IPointerTypeSymbol ptr:
                foreach (var inner in ExpandTypeSymbols(ptr.PointedAtType))
                    yield return inner;
                yield break;
            case INamedTypeSymbol named:
                yield return named;
                foreach (var arg in named.TypeArguments)
                {
                    foreach (var inner in ExpandTypeSymbols(arg))
                        yield return inner;
                }
                yield break;
            default:
                yield return type;
                yield break;
        }
    }
}

internal sealed class TargetKeyComparer : IEqualityComparer<(string? Asm, string? Ns, string? Full, bool IsUsing)>
{
    public static readonly TargetKeyComparer OrdinalIgnoreCase = new();

    public bool Equals((string? Asm, string? Ns, string? Full, bool IsUsing) x, (string? Asm, string? Ns, string? Full, bool IsUsing) y) =>
        StringComparer.OrdinalIgnoreCase.Equals(x.Asm, y.Asm)
        && StringComparer.OrdinalIgnoreCase.Equals(x.Ns, y.Ns)
        && StringComparer.OrdinalIgnoreCase.Equals(x.Full, y.Full)
        && x.IsUsing == y.IsUsing;

    public int GetHashCode((string? Asm, string? Ns, string? Full, bool IsUsing) obj) =>
        HashCode.Combine(
            obj.Asm is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Asm),
            obj.Ns is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Ns),
            obj.Full is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Full),
            obj.IsUsing);
}

internal sealed class SymbolDepKeyComparer : IEqualityComparer<(string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing)>
{
    public static readonly SymbolDepKeyComparer OrdinalIgnoreCase = new();

    public bool Equals(
        (string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing) x,
        (string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing) y) =>
        StringComparer.OrdinalIgnoreCase.Equals(x.RelPath, y.RelPath)
        && StringComparer.Ordinal.Equals(x.Member, y.Member)
        && StringComparer.Ordinal.Equals(x.Needle, y.Needle)
        && StringComparer.OrdinalIgnoreCase.Equals(x.Asm, y.Asm)
        && StringComparer.OrdinalIgnoreCase.Equals(x.FullName, y.FullName)
        && x.IsUsing == y.IsUsing;

    public int GetHashCode((string RelPath, string Member, string Needle, string? Asm, string? FullName, bool IsUsing) obj) =>
        HashCode.Combine(
            StringComparer.OrdinalIgnoreCase.GetHashCode(obj.RelPath),
            StringComparer.Ordinal.GetHashCode(obj.Member),
            StringComparer.Ordinal.GetHashCode(obj.Needle),
            obj.Asm is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Asm),
            obj.FullName is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.FullName),
            obj.IsUsing);
}
