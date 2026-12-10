/// Описания слоёв для карточек на архитектурных диаграммах.
module texts aspec_mspec_texts_ru
    namespace Guiders.Architecture.Self.Texts
    language = "ru-RU"

    | target               | label                                                        |
    | modeling_core        | Базовые типы, идентификаторы и логические пути (F#)          |
    | modeling_language    | Контракты языкового центра (F#)                              |
    | modeling_parse       | Ядро L(Sigma): лексер, парсер, AstPrinter, компилятор (F#)   |
    | modeling_relations   | Модели связей и скобочных якорей (F#)                        |
    | modeling_session     | Граф решения и патчи сессии IDE (F#)                         |
    | ide_session          | Загрузка .slnx/.csproj и индексация сессии                   |
    | relations_exec       | Резолверы якорей C# и инжест связей                          |
    | arch_core            | Компилятор ASpec, политика правил, ядро и reverse/scaffold   |
    | arch_render          | Рендереры ELK и architecture-beta                           |
    | arch_engine_archunit | Зонд ArchUnitNET по скомпилированным сборкам                 |
    | arch_engine_roslyn   | Зонд Roslyn по исходникам и семантической модели C#          |
    | arch_cli             | CLI-корень, DI-сборка и источники данных (DataAcquisition)   |
    | ui_extern            | Запрещённые UI-фреймворки (Blazor, Avalonia, WPF)            |
    | fs_io                | Прямой файловый ввод-вывод (System.IO.File / Directory)      |
end texts
