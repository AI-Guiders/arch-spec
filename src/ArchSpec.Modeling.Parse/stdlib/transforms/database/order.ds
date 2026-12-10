/// Сортировка выборки на стороне БД (`ORDER BY`) при компиляции SQL-запроса слота.
module transform order
namespace ArchSpec.Std.Transformations.Database

type_effect = identity
locality = database
/// Колонка сортировки.
param by = ident
/// Направление сортировки: `asc` (по возрастанию) или `desc` (по убыванию).
param direction = ident
