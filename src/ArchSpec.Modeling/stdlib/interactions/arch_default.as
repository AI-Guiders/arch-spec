/// Стандартная таблица взаимодействий с архитектурной диаграммой.
module interaction arch_default
namespace ArchSpec.Std.Interactions

notation = auto

| trigger | target | action      |
| <Esc>   | canvas | clear_focus |
| LMB     | node   | focus       |
| <C-LMB> | node   | select_add  |
