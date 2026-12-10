namespace ArchSpec.CodeCenter

open AIGuiders.Platform.Modeling.CodeCenter

module ArchSpecCodeCenterSession =

    let createDocumentSession (documentId: string) (text: string) =
        DocumentSession.createWithProviders
            documentId
            text
            ArchSpecDocumentLanguageProfile.instance
            ArchSpecCompletion.getCompletions
            ArchSpecCompletion.getStructuralCompletions
