module archboard arch_portal
namespace ArchSpec.Portal

title = "ArchSpec"
toolbar
  [ focus_layer color_by ]
end toolbar
filters
  | id          | bind  | column  | label     | widget   |
  | focus_layer | field | layer   | Layer     | combobox |
  | color_by    | field | colorby | Color by  | combobox |
end filters

layout
  [ arch_graph ]
end layout

card arch_graph as "Graph"
  on click
    | source | set           |
    | row    | focus_layer=y |
  end click
  diagram mermaid
    value = scene
  end mermaid
end card
