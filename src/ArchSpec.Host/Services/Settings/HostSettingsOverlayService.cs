using ArchSpec.Execution.Runtime;
using ArchSpec.Execution.Compilation;
using ArchSpec.Host.Configuration;
using ArchSpec.Host.Data;
using ArchSpec.Abstractions.Hosting;
using ArchSpec.Host.Services.Abstractions;
using ArchSpec.Surface.Blazor.Services.Presentation;
using Microsoft.EntityFrameworkCore;
using OutWit.Database.EntityFramework.Extensions;

namespace ArchSpec.Host.Services.Settings;

/// <summary>Apply WitDB host_settings onto bootstrap (ARCHSPEC-ADR-0042).</summary>
public sealed class HostSettingsOverlayService(IHostDatabaseInitializer hostDatabase) : IHostSettingsOverlay
{
    public void Apply(ArchSpecTomlRoot bootstrap)
    {
        var dbPath = hostDatabase.ResolveDatabasePath(bootstrap);
        try
        {
            hostDatabase.EnsureDatabase(dbPath);
        }
        catch
        {
            // Missing provider / ACL — keep toml-only bootstrap.
            return;
        }

        var options = new DbContextOptionsBuilder<ArchSpecHostDbContext>()
            .UseWitDb($"Data Source={dbPath}")
            .Options;
        using var db = new ArchSpecHostDbContext(options);
        MigrateLegacyPresentationLanguage(db);
        var rows = db.HostSettings.AsNoTracking().ToList();
        if (rows.Count == 0)
        {
            return;
        }

        ApplyAccess(bootstrap, rows);
        ApplyPresentation(bootstrap, rows);
        ApplyReportTime(bootstrap, rows);
    }

    private static void ApplyAccess(ArchSpecTomlRoot bootstrap, List<HostSettingEntity> rows)
    {
        var apiKey = Get(rows, HostSettingsSections.SectionAccess, "api_key");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            bootstrap.Access.ApiKey = apiKey;
        }
    }

    private static void ApplyPresentation(ArchSpecTomlRoot bootstrap, List<HostSettingEntity> rows)
    {
        var tz = Get(rows, HostSettingsSections.SectionPresentation, HostSettingsSections.KeyDisplayTimeZone);
        bootstrap.Presentation.DisplayTimeZone = HostOpsResolution.ResolveDisplayTimeZone(
            bootstrap.Presentation.DisplayTimeZone,
            bootstrap.Presentation.DisplayTimeZone,
            string.IsNullOrWhiteSpace(tz) ? null : tz.Trim());

        var scheme = Get(rows, HostSettingsSections.SectionPresentation, HostSettingsSections.KeyColorScheme);
        bootstrap.Presentation.ColorScheme = HostOpsResolution.ResolveColorScheme(
            bootstrap.Presentation.ColorScheme,
            bootstrap.Presentation.ColorScheme,
            string.IsNullOrWhiteSpace(scheme) ? null : scheme.Trim().ToLowerInvariant());

        var language = Get(rows, HostSettingsSections.SectionPresentation, HostSettingsSections.KeyLanguage);
        var witdbLanguage = string.IsNullOrWhiteSpace(language)
            ? null
            : ArchSpecCultures.NormalizeStoredLanguage(language);
        bootstrap.Presentation.Language = HostOpsResolution.ResolveLanguage(
            bootstrap.Presentation.Language,
            bootstrap.Presentation.Language,
            witdbLanguage);

        var largeLayout = Get(rows, HostSettingsSections.SectionPresentation, HostSettingsSections.KeyLargeFieldFilterLayout);
        if (!string.IsNullOrWhiteSpace(largeLayout))
        {
            bootstrap.Presentation.LargeFieldFilterLayout = FilterLargeListOptions.Normalize(largeLayout);
        }
    }

    private static void MigrateLegacyPresentationLanguage(ArchSpecHostDbContext db)
    {
        var row = db.HostSettings.FirstOrDefault(x =>
            x.Section == HostSettingsSections.SectionPresentation
            && x.Key == HostSettingsSections.KeyLanguage);
        if (row is null || string.IsNullOrWhiteSpace(row.Value))
        {
            return;
        }

        var normalized = ArchSpecCultures.NormalizeStoredLanguage(row.Value);
        if (string.Equals(row.Value.Trim(), normalized, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        row.Value = normalized;
        row.UpdatedAt = DateTimeOffset.UtcNow;
        row.UpdatedBy = "culture-migration";
        db.SaveChanges();
    }

    private static void ApplyReportTime(ArchSpecTomlRoot bootstrap, List<HostSettingEntity> rows)
    {
        var settings = rows
            .Where(r => string.Equals(r.Section, HostSettingsSections.SectionReportTime, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(r => r.Key, r => r.Value, StringComparer.OrdinalIgnoreCase);
        if (settings.Count == 0)
        {
            return;
        }

        bootstrap.ReportTime.ApplyFromSettings(settings);
    }

    private static string? Get(List<HostSettingEntity> rows, string section, string key) =>
        rows.FirstOrDefault(r =>
                string.Equals(r.Section, section, StringComparison.OrdinalIgnoreCase)
                && string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase))
            ?.Value;
}
