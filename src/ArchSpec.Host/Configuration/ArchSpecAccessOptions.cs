namespace ArchSpec.Host.Configuration;

/// <summary>Host access gate — [access] api_key in ops TOML or WitDB Control Center.</summary>
public sealed class ArchSpecAccessOptions
{
    public const string HeaderName = "X-Api-Key";
    public const string CookieName = "archspec-access";
    public const string QueryName = "api_key";

    public string ApiKey { get; set; } = string.Empty;

    public bool IsRequired => !string.IsNullOrWhiteSpace(ApiKey);
}
