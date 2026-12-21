/// Описания слоёв и связей спеки ArchSpec.
module texts archspec.texts.ru
namespace ArchSpec.Self.Texts

language = "ru-RU"

| target          | label                                                               |
| abstractions    | Контракты, интерфейсы плагинов и базовые DTO                        |
| modeling        | Модель, компилятор .as/.asproj и проверка политик (F#)              |
| execution       | DI-композиция, CLI-оркестрация и загрузка проектов                  |
| ui_core         | Контракты визуализации и хост виджетов                              |
| render_pipeline | Конвейер рендера сцены в Mermaid ELK и architecture-beta            |
| engine_plugins  | Движки проверки архитектуры: Roslyn и ArchUnitNET                   |
| viz_plugins     | Плагины визуализации (Mermaid, Builtins) и UI-стек SelfMade         |
| surface_blazor  | Веб-поверхность Blazor                                              |
| host            | Веб-хост (тонкий bootstrap + DI, без домена и парсинга)             |
| cli             | CLI-точка входа (asc)                                                 |
| testing         | Программный API проверки архитектуры для автотестов (F#)            |
| lang_spec       | Внешний пакет парсера языка L(Sigma)                                |
| ui_extern       | UI-фреймворки (запрещены в ядре)                                    |
| fs_io           | Прямой файловый ввод-вывод                                          |
