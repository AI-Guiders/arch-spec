/// Описания слоёв и связей спеки ArchSpec.
module texts archspec.texts.ru
namespace ArchSpec.Self.Texts

language = "ru-RU"

| target                | label                                                                   |
| abstractions          | Базовые контракты, анализаторы, модели данных                           |
| modeling              | F# ядро моделей и парсеры AS                                            |
| execution             | Компиляция, рантайм и ядро исполнения                                   |
| arch_domain           | Архитектурный компилятор, ядро, рендеры ELK/beta и движки ArchUnit/Roslyn |
| ui_core               | Презентация, фильтры, реестры визуализации и композиция                 |
| viz_plugins           | Плагины визуализации (Builtins, Mermaid), фильтры и стек SelfMade       |
| surface_blazor        | Веб-поверхность Blazor                                                  |
| ext_plugins           | Внешние плагины (Studio, Commands, Export, ViewSwitch, WitDb)           |
| apps                  | Входные приложения: ArchSpec.Host, asc CLI, LanguageServer, DocGen      |
| lang_spec             | Внешний пакет генератора языков L(Sigma)                                |
| ui_extern             | UI-фреймворки (запрещены в ядре)                                        |
| fs_io                 | Прямой файловый ввод-вывод                                              |
