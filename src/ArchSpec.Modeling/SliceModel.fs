namespace ArchSpec.Modeling

/// <summary>Domain definition of an architectural graph slice dimension.</summary>
type SliceDefinition =
    { Id: string
      Label: string
      WidgetId: string
      Options: string[]
      SingleSelect: bool }
