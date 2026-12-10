namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.CodeCenter

/// ArchSpec planet Language Profile for federation Code Center (GUIDERS-ADR-0067 slice).
type ArchSpecDocumentLanguageProfile() =
    interface IDocumentLanguageProfile with
        member _.ProfileRef = { ProfileId = "archspec.block"; Flavour = None }
        member _.Surface = SurfaceFamily.BlockText
        member _.Rebuild text = ArchSpecDocumentGraph.rebuildFromText text
        member _.PlanStructural snapshot edit = ArchSpecStructuralPlanner.plan snapshot edit

        member _.AvailableProjections () = ArchSpecProjectionHints.availableProjections ()

module ArchSpecDocumentLanguageProfile =
    let instance : IDocumentLanguageProfile = ArchSpecDocumentLanguageProfile()
