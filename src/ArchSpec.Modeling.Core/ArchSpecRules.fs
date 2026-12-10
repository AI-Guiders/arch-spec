namespace ArchSpec.Modeling.Core

open System
open System.Collections.Concurrent
open System.IO
open System.Reflection

module private RuleManifestLoader =

    let loadRuleTexts (resourceName: string) : Map<string, string> =
        let assembly = Assembly.GetExecutingAssembly()
        use stream = assembly.GetManifestResourceStream(resourceName)
        if isNull stream then
            Map.empty
        else
            use reader = new StreamReader(stream)
            let lines =
                reader.ReadToEnd().Split([| '\r'; '\n' |], StringSplitOptions.RemoveEmptyEntries)
                |> Array.map (fun l -> l.Trim())
                |> Array.filter (fun l -> l.StartsWith('|'))

            if lines.Length <= 1 then
                Map.empty
            else
                lines.[1..]
                |> Array.choose (fun line ->
                    let normalized = line.Replace(@"\|", "\u001F")
                    let cells = normalized.Split('|', StringSplitOptions.RemoveEmptyEntries ||| StringSplitOptions.TrimEntries)
                    if cells.Length >= 2 && not (cells.[0] |> Seq.forall (fun c -> c = '-')) then
                        let key =
                            if cells.[0].StartsWith("rule.", StringComparison.OrdinalIgnoreCase) then
                                cells.[0].Substring(5)
                            else
                                cells.[0]
                        let label = cells.[1].Replace("\u001F", "|")
                        Some(key, label)
                    else
                        None)
                |> Map.ofArray

    let textsEn = lazy (loadRuleTexts "stdlib/texts/rules.en.ds")
    let textsRu = lazy (loadRuleTexts "stdlib/texts/rules.ru.ds")

/// <summary>Language rule identifier (SSOT).</summary>
[<RequireQualifiedAccess>]
type ArchSpecRule =
    | ExtraEndBlock
    | MismatchedEndKeyword
    | MismatchedEndIdentifier
    | UnclosedBlock
    | EmptyOutlineSpan
    | CardReferenceOutsideCards
    | RoundTripOutlineChanged
    | ImportAfterCode
    | UnclosedToken
    | UnexpectedToken
    | ParseError
    | InvalidUnitHeader
    | UnexpectedStatement
    | DuplicateDeclaration
    | MissingRequiredMember
    | UnknownPropertyOrColumn
    | InvalidValueLiteral
    | MalformedTable
    | ScopeMismatch
    | UnresolvedImportOrReference
    | TypeMismatch

/// <summary>Self-contained rule/checker descriptor: owns its Id, Code, Severity, Title, and typed Exception factory.</summary>
and [<CustomEquality; NoComparison>] ArchSpecRuleDescriptor =
    { Id: string
      Rule: ArchSpecRule
      Code: string
      Severity: ArchSpecDiagnosticSeverity
      Title: string
      CreateException: string * int option -> ArchSpecParseException }

    override this.Equals(obj) =
        match obj with
        | :? ArchSpecRuleDescriptor as other ->
            String.Equals(this.Id, other.Id, StringComparison.OrdinalIgnoreCase)
        | _ -> false

    override this.GetHashCode() = StringComparer.OrdinalIgnoreCase.GetHashCode(this.Id)

/// <summary>Base parse/validation exception owned by a required <see cref="ArchSpecRuleDescriptor"/>.</summary>
and ArchSpecParseException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit Exception(message)

    new(message: string, ?sourceOffset: int) =
        ArchSpecParseException(ArchSpecRules.descriptor ArchSpecRule.ParseError, message, ?sourceOffset = sourceOffset)

    /// <summary>0-based character offset in source text, when known.</summary>
    member _.SourceOffset = sourceOffset |> Option.toNullable

    /// <summary>Rule descriptor that produced this exception (never None).</summary>
    member _.Descriptor = descriptor

    /// <summary>Language rule violated by this error.</summary>
    member _.Rule = descriptor.Rule

    /// <summary>Stable DS### diagnostic code for this error.</summary>
    member _.Code = descriptor.Code

    /// <summary>Diagnostic severity from the owning rule.</summary>
    member _.Severity = descriptor.Severity

/// <summary>DS001..DS004: Block balance exception (`end` without opener, mismatched keyword/id, or unclosed block).</summary>
and ArchSpecBlockBalanceException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)

/// <summary>DS020: Unclosed lexical token (`"…"`, `"""…"""`, `[[…]]`, or `/* … */`).</summary>
and ArchSpecUnclosedTokenException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecUnclosedTokenException(ArchSpecRules.descriptor ArchSpecRule.UnclosedToken, message, ?sourceOffset = sourceOffset)

/// <summary>DS021: Unexpected lexical character or malformed token (`-`, `#`, unknown symbol).</summary>
and ArchSpecUnexpectedTokenException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecUnexpectedTokenException(ArchSpecRules.descriptor ArchSpecRule.UnexpectedToken, message, ?sourceOffset = sourceOffset)

/// <summary>DS010: Missing or mismatched `module &lt;kind&gt; &lt;id&gt;` header or duplicate `namespace` directive.</summary>
and ArchSpecUnitHeaderException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecUnitHeaderException(ArchSpecRules.descriptor ArchSpecRule.InvalidUnitHeader, message, ?sourceOffset = sourceOffset)

/// <summary>DS011: Unexpected statement, clause, or block inside a container.</summary>
and ArchSpecUnexpectedStatementException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecUnexpectedStatementException(ArchSpecRules.descriptor ArchSpecRule.UnexpectedStatement, message, ?sourceOffset = sourceOffset)

/// <summary>DS012: Duplicate declaration of a type, field, group, link, filter, source, transformer, or property.</summary>
and ArchSpecDuplicateDeclarationException(descriptor: ArchSpecRuleDescriptor, identifier: string, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(identifier: string, message: string, ?sourceOffset: int) =
        ArchSpecDuplicateDeclarationException(ArchSpecRules.descriptor ArchSpecRule.DuplicateDeclaration, identifier, message, ?sourceOffset = sourceOffset)
    member _.Identifier = identifier

/// <summary>DS013: Missing required block, property, or table cell.</summary>
and ArchSpecMissingMemberException(descriptor: ArchSpecRuleDescriptor, memberName: string, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(memberName: string, message: string, ?sourceOffset: int) =
        ArchSpecMissingMemberException(ArchSpecRules.descriptor ArchSpecRule.MissingRequiredMember, memberName, message, ?sourceOffset = sourceOffset)
    member _.MemberName = memberName

/// <summary>DS014: Unknown property key or table column outside the construct's schema/vocabulary.</summary>
and ArchSpecUnknownPropertyException(descriptor: ArchSpecRuleDescriptor, propertyName: string, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(propertyName: string, message: string, ?sourceOffset: int) =
        ArchSpecUnknownPropertyException(ArchSpecRules.descriptor ArchSpecRule.UnknownPropertyOrColumn, propertyName, message, ?sourceOffset = sourceOffset)
    member _.PropertyName = propertyName

/// <summary>DS015: Invalid value literal or value-type constraint violation.</summary>
and ArchSpecInvalidValueException(descriptor: ArchSpecRuleDescriptor, message: string, ?propertyName: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?propertyName: string, ?sourceOffset: int) =
        ArchSpecInvalidValueException(ArchSpecRules.descriptor ArchSpecRule.InvalidValueLiteral, message, ?propertyName = propertyName, ?sourceOffset = sourceOffset)
    member _.PropertyName = propertyName

/// <summary>DS016: Malformed pipe table (e.g. header row with no data rows).</summary>
and ArchSpecTableStructureException(descriptor: ArchSpecRuleDescriptor, tableName: string, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(tableName: string, message: string, ?sourceOffset: int) =
        ArchSpecTableStructureException(ArchSpecRules.descriptor ArchSpecRule.MalformedTable, tableName, message, ?sourceOffset = sourceOffset)
    member _.TableName = tableName

/// <summary>DS017: Layout scope mismatch or flow link placed in the wrong qualified flow block.</summary>
and ArchSpecScopeMismatchException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecScopeMismatchException(ArchSpecRules.descriptor ArchSpecRule.ScopeMismatch, message, ?sourceOffset = sourceOffset)

/// <summary>DS018: Unresolved module import, diagram, type, palette, or flow node reference.</summary>
and ArchSpecUnresolvedReferenceException(descriptor: ArchSpecRuleDescriptor, target: string, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(target: string, message: string, ?sourceOffset: int) =
        ArchSpecUnresolvedReferenceException(ArchSpecRules.descriptor ArchSpecRule.UnresolvedImportOrReference, target, message, ?sourceOffset = sourceOffset)
    member _.Target = target

/// <summary>DS019: Type mismatch across ports, fields, or composite sources.</summary>
and ArchSpecTypeMismatchException(descriptor: ArchSpecRuleDescriptor, message: string, ?sourceOffset: int) =
    inherit ArchSpecParseException(descriptor, message, ?sourceOffset = sourceOffset)
    new(message: string, ?sourceOffset: int) =
        ArchSpecTypeMismatchException(ArchSpecRules.descriptor ArchSpecRule.TypeMismatch, message, ?sourceOffset = sourceOffset)

/// <summary>Open registry of rule/checker descriptors + embedded <c>stdlib/rules/rules.ds</c> checker manifest.</summary>
and ArchSpecRules private () =

    static let parseSeverity (raw: string) =
        match raw.Trim().ToLowerInvariant() with
        | "warning" | "warn" -> ArchSpecDiagnosticSeverity.Warning
        | "info" | "information" -> ArchSpecDiagnosticSeverity.Information
        | _ -> ArchSpecDiagnosticSeverity.Error

    static let configuredCheckers : Map<string, ArchSpecDiagnosticSeverity> =
        let assembly = Assembly.GetExecutingAssembly()
        use stream = assembly.GetManifestResourceStream("stdlib/rules/rules.ds")
        if isNull stream then
            Map.empty
        else
            use reader = new StreamReader(stream)
            let lines =
                reader.ReadToEnd().Split([| '\r'; '\n' |], StringSplitOptions.RemoveEmptyEntries)
                |> Array.map (fun l -> l.Trim())
                |> Array.filter (fun l -> l.StartsWith('|'))

            if lines.Length <= 1 then
                Map.empty
            else
                lines.[1..]
                |> Array.choose (fun line ->
                    let cells = line.Split('|', StringSplitOptions.RemoveEmptyEntries ||| StringSplitOptions.TrimEntries)
                    if cells.Length >= 2 && not (cells.[0] |> Seq.forall (fun c -> c = '-')) then
                        Some(cells.[0], parseSeverity cells.[1])
                    else
                        None)
                |> Map.ofArray

    static let resolveTitle id =
        RuleManifestLoader.textsEn.Value |> Map.tryFind id |> Option.defaultValue id

    static let mk id rule code defaultSeverity ctor =
        let severity =
            configuredCheckers
            |> Map.tryFind id
            |> Option.defaultValue defaultSeverity

        let title = resolveTitle id

        let rec d =
            { Id = id
              Rule = rule
              Code = code
              Severity = severity
              Title = title
              CreateException = fun (msg, off) -> ctor d msg off }
        d

    static let builtinDescriptors =
        [ mk "ExtraEndBlock" ArchSpecRule.ExtraEndBlock "DS001" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecBlockBalanceException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "MismatchedEndKeyword" ArchSpecRule.MismatchedEndKeyword "DS002" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecBlockBalanceException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "MismatchedEndIdentifier" ArchSpecRule.MismatchedEndIdentifier "DS003" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecBlockBalanceException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnclosedBlock" ArchSpecRule.UnclosedBlock "DS004" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecBlockBalanceException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "EmptyOutlineSpan" ArchSpecRule.EmptyOutlineSpan "DS005" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecParseException(d, msg, ?sourceOffset = off))
          mk "CardReferenceOutsideCards" ArchSpecRule.CardReferenceOutsideCards "DS006" ArchSpecDiagnosticSeverity.Warning
              (fun d msg off -> ArchSpecScopeMismatchException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "RoundTripOutlineChanged" ArchSpecRule.RoundTripOutlineChanged "DS007" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecParseException(d, msg, ?sourceOffset = off))
          mk "ImportAfterCode" ArchSpecRule.ImportAfterCode "DS008" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnitHeaderException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "ParseError" ArchSpecRule.ParseError "DS009" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecParseException(d, msg, ?sourceOffset = off))
          mk "InvalidUnitHeader" ArchSpecRule.InvalidUnitHeader "DS010" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnitHeaderException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnexpectedStatement" ArchSpecRule.UnexpectedStatement "DS011" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnexpectedStatementException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "DuplicateDeclaration" ArchSpecRule.DuplicateDeclaration "DS012" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecDuplicateDeclarationException(d, "", msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "MissingRequiredMember" ArchSpecRule.MissingRequiredMember "DS013" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecMissingMemberException(d, "", msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnknownPropertyOrColumn" ArchSpecRule.UnknownPropertyOrColumn "DS014" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnknownPropertyException(d, "", msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "InvalidValueLiteral" ArchSpecRule.InvalidValueLiteral "DS015" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecInvalidValueException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "MalformedTable" ArchSpecRule.MalformedTable "DS016" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecTableStructureException(d, "", msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "ScopeMismatch" ArchSpecRule.ScopeMismatch "DS017" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecScopeMismatchException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnresolvedImportOrReference" ArchSpecRule.UnresolvedImportOrReference "DS018" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnresolvedReferenceException(d, "", msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "TypeMismatch" ArchSpecRule.TypeMismatch "DS019" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecTypeMismatchException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnclosedToken" ArchSpecRule.UnclosedToken "DS020" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnclosedTokenException(d, msg, ?sourceOffset = off) :> ArchSpecParseException)
          mk "UnexpectedToken" ArchSpecRule.UnexpectedToken "DS021" ArchSpecDiagnosticSeverity.Error
              (fun d msg off -> ArchSpecUnexpectedTokenException(d, msg, ?sourceOffset = off) :> ArchSpecParseException) ]

    static let byRule = builtinDescriptors |> List.map (fun d -> d.Rule, d) |> Map.ofList
    static let byCode = ConcurrentDictionary<string, ArchSpecRuleDescriptor>(StringComparer.OrdinalIgnoreCase)
    static let byId = ConcurrentDictionary<string, ArchSpecRuleDescriptor>(StringComparer.OrdinalIgnoreCase)

    static do
        for d in builtinDescriptors do
            byCode.[d.Code] <- d
            byId.[d.Id] <- d

    static member register(descriptor: ArchSpecRuleDescriptor) =
        byCode.[descriptor.Code] <- descriptor
        byId.[descriptor.Id] <- descriptor

    static member isCheckerEnabled(checkerId: string) =
        configuredCheckers.IsEmpty || configuredCheckers.ContainsKey checkerId

    static member configuredSeverity(checkerId: string, fallback: ArchSpecDiagnosticSeverity) =
        configuredCheckers |> Map.tryFind checkerId |> Option.defaultValue fallback

    static member allDescriptors = builtinDescriptors
    static member all = builtinDescriptors |> List.map (fun d -> d.Rule)
    static member descriptor(rule: ArchSpecRule) = byRule.[rule]
    static member tryById(id: string) =
        match byId.TryGetValue id with
        | true, d -> Some d
        | false, _ -> None
    static member code(rule: ArchSpecRule) = byRule.[rule].Code
    static member severity(rule: ArchSpecRule) = byRule.[rule].Severity
    static member title(rule: ArchSpecRule) = byRule.[rule].Title
    static member tryOfCode(value: string) =
        match byCode.TryGetValue value with
        | true, d -> Some d.Rule
        | false, _ -> None
    static member createException (rule: ArchSpecRule) (message: string) (sourceOffset: int option) =
        byRule.[rule].CreateException(message, sourceOffset)
    static member raiseRule (rule: ArchSpecRule) (message: string) (sourceOffset: int option) =
        raise (byRule.[rule].CreateException(message, sourceOffset))

    /// <summary>Resolve a rule message template from embedded <c>stdlib/texts/rules.*.ds</c> by key (e.g. <c>TypeMismatch.role_requires_numeric</c>).</summary>
    static member tryResolveText(key: string, ?language: string) : string option =
        let normalizedKey =
            if key.StartsWith("rule.", StringComparison.OrdinalIgnoreCase) then key.Substring(5) else key
        let useRu =
            match language with
            | Some lang when lang.StartsWith("ru", StringComparison.OrdinalIgnoreCase) -> true
            | _ -> false
        if useRu then
            RuleManifestLoader.textsRu.Value |> Map.tryFind normalizedKey |> Option.orElseWith (fun () -> RuleManifestLoader.textsEn.Value |> Map.tryFind normalizedKey)
        else
            RuleManifestLoader.textsEn.Value |> Map.tryFind normalizedKey

    /// <summary>Format a diagnostic message from embedded <c>stdlib/texts/rules.en.ds</c> using positional arguments.</summary>
    static member formatMessage(key: string, [<ParamArray>] args: obj[]) : string =
        match ArchSpecRules.tryResolveText(key) with
        | Some template -> String.Format(System.Globalization.CultureInfo.InvariantCulture, template, args)
        | None -> key
