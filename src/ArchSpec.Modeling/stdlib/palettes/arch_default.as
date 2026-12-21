/// Стандартная цветовая палитра архитектурных диаграмм ArchSpec (stdlib).
module palette arch_default
namespace ArchSpec.Stdlib.Palettes

const blue = "#a3c4f3"
const blue_stroke = "#3d6ea8"
const green = "#c7e5c0"
const green_stroke = "#4f7d2d"
const purple = "#e2d3f3"
const purple_stroke = "#7a58a8"
const pink = "#f3c7cc"
const pink_stroke = "#a85a63"
const slate = "#cfd8e3"
const slate_stroke = "#5b6b7d"
const amber = "#f5d6a0"
const amber_stroke = "#b58a3a"
const gray = "#e8e8e8"
const gray_stroke = "#9a9a9a"
const teal = "#b8e3e6"
const teal_stroke = "#3e8a91"
const ink = "#111111"

default = green
default.stroke = green_stroke
default.color = ink

assembly = green
assembly.stroke = green_stroke
namespace = blue
namespace.stroke = blue_stroke
external = gray
external.stroke = gray_stroke
api = pink
api.stroke = pink_stroke

modeling = blue
modeling.stroke = blue_stroke
execution = green
execution.stroke = green_stroke
contract = purple
contract.stroke = purple_stroke
plugin = pink
plugin.stroke = pink_stroke
surface = slate
surface.stroke = slate_stroke
text = amber
text.stroke = amber_stroke
boundary = gray
boundary.stroke = gray_stroke
domain = amber
domain.stroke = amber_stroke
visualization = teal
visualization.stroke = teal_stroke

colors = [blue, green, purple, pink, slate, amber]
