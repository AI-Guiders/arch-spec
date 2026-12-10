namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.CodeCenter

module ArchSpecDocumentGraph =

    let rebuildFromText (text: string) : DocumentSnapshot =
        let snapshot, _, _ = ArchSpecProfileRebuild.rebuild text
        snapshot

    let rebuildWithConceptGraph (text: string) =
        ArchSpecProfileRebuild.rebuild text
