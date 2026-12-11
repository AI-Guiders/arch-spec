using System.Text;
using System.Text.Json;
using ArchSpec.Host.Services.Abstractions;
using Tomlyn;

namespace ArchSpec.Host.Configuration;

public sealed class ArchSpecTomlLoader : IArchSpecTomlLoader
{
    private static readonly TomlSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public ArchSpecTomlRoot LoadFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("ArchSpec config not found.", path);
        }

        var text = File.ReadAllText(path, Encoding.UTF8);
        return TomlSerializer.Deserialize<ArchSpecTomlRoot>(text, SerializerOptions)
            ?? new ArchSpecTomlRoot();
    }

    public ArchSpecTomlRoot Merge(ArchSpecTomlRoot root, ArchSpecTomlRoot overlay)
    {
        if (!string.IsNullOrWhiteSpace(overlay.Host.ServiceName))
            root.Host.ServiceName = overlay.Host.ServiceName;
        if (!string.IsNullOrWhiteSpace(overlay.Host.ProductTitle))
            root.Host.ProductTitle = overlay.Host.ProductTitle;
        if (!string.IsNullOrWhiteSpace(overlay.Host.SpecDirectory))
            root.Host.SpecDirectory = overlay.Host.SpecDirectory;

        if (!string.IsNullOrWhiteSpace(overlay.Access.ApiKey))
            root.Access.ApiKey = overlay.Access.ApiKey;

        if (!string.IsNullOrWhiteSpace(overlay.Presentation.ColorScheme))
            root.Presentation.ColorScheme = overlay.Presentation.ColorScheme;
        if (!string.IsNullOrWhiteSpace(overlay.Presentation.Language))
            root.Presentation.Language = overlay.Presentation.Language;
        if (!string.IsNullOrWhiteSpace(overlay.Presentation.RenderStack))
            root.Presentation.RenderStack = overlay.Presentation.RenderStack;

        if (!string.IsNullOrWhiteSpace(overlay.Plugins.ActiveBundle))
            root.Plugins.ActiveBundle = overlay.Plugins.ActiveBundle;
        if (overlay.Plugins.Bundles.Count > 0)
            root.Plugins.Bundles = overlay.Plugins.Bundles;
        if (overlay.Plugins.Load.Count > 0)
            root.Plugins.Load = overlay.Plugins.Load;

        if (overlay.Links.Count > 0)
            root.Links = overlay.Links;

        return root;
    }

    public IEnumerable<KeyValuePair<string, string?>> Flatten(ArchSpecTomlRoot root)
    {
        yield return new KeyValuePair<string, string?>("ArchSpec:Access:ApiKey", root.Access.ApiKey);
        yield return new KeyValuePair<string, string?>("ArchSpec:Presentation:ColorScheme", root.Presentation.ColorScheme);
        yield return new KeyValuePair<string, string?>("ArchSpec:Presentation:Language", root.Presentation.Language);
        yield return new KeyValuePair<string, string?>("ArchSpec:Presentation:RenderStack", root.Presentation.RenderStack);
    }
}
