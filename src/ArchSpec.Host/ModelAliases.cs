// Ручная миграция: Host читает F# IR, не содержит собственной модели.
global using LayoutBoardDefinition = ArchSpec.Modeling.Parse.Layout.LayoutBoardDefinition;
global using HostDocument = ArchSpec.Modeling.Parse.Host.HostDocument;
global using FilterKind = ArchSpec.Modeling.Parse.Filter.FilterKind;
global using DashboardDocument = ArchSpec.Modeling.Parse.Document.DashboardDocument;
global using CardClickEffect = ArchSpec.Modeling.Parse.Card.CardClickEffect;
global using ShowSelectionEffect = ArchSpec.Modeling.Parse.Card.CardClickEffect;
