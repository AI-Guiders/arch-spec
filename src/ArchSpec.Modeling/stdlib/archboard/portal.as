/// Встроенная доска архитектурного портала.
module archboard arch_portal
namespace ArchSpec.Std.Archboard

import interactions from ArchSpec.Std.Interactions

title = "ArchSpec"

toolbar
  sticky = line
  [ spec color_by engine status verify_code ]
end toolbar

filters
  | id       | bind  | column  | label     | widget   |
  | spec     | field | spec    | Спека     | combobox |
  | color_by | field | colorby | Раскраска | combobox |
  | engine   | field | engine  | Движок    | combobox |
  | status   | field | status  | Связи     | combobox |
end filters

layout
  [ violations:4 arch_graph:8 ]
end layout

card arch_graph as "ArchSpec"
  use interaction arch_default
  diagram mermaid
    palette = arch_default
  end mermaid
end card
