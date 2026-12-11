using ArchSpec.Host.Configuration;

namespace ArchSpec.Surface.Blazor.Services.Presentation;

public sealed record HostExternalLink(string Label, string Url, string Target, bool Topbar, bool Settings);

public sealed class HostExternalLinksProvider(ArchSpecTomlRoot bootstrap)
{
    public IReadOnlyList<HostExternalLink> ForStartupRuntime() =>
        bootstrap.Links
            .Select(link => new HostExternalLink(
                link.Label.Trim(),
                link.Url.Trim(),
                string.IsNullOrWhiteSpace(link.Target) ? "_blank" : link.Target.Trim(),
                link.Topbar ?? true,
                link.Settings ?? true))
            .ToList();
}
