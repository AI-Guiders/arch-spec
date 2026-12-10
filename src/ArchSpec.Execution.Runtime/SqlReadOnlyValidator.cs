namespace ArchSpec.Execution.Runtime;

/// <summary>
/// Проверка текста <c>datasource sql</c> и имён <c>datasource view</c> при разборе спеки.
/// SSOT: <c>ArchSpec.Modeling.Parse.DataSource.SqlReadOnlyValidator</c> (F#).
/// </summary>
public static class SqlReadOnlyValidator
{
    public static void ValidateViewReference(string qualifiedName)
    {
        try
        {
            Modeling.Parse.DataSource.SqlReadOnlyValidator.validateViewReference(qualifiedName);
        }
        catch (ArchSpec.Modeling.Core.ArchSpecParseException ex)
        {
            throw new ArchSpecParseException(ex.Message, ex.SourceOffset);
        }
    }

    public static void ValidateSqlBody(string sql)
    {
        try
        {
            Modeling.Parse.DataSource.SqlReadOnlyValidator.validateSqlBody(sql);
        }
        catch (ArchSpec.Modeling.Core.ArchSpecParseException ex)
        {
            throw new ArchSpecParseException(ex.Message, ex.SourceOffset);
        }
    }
}
