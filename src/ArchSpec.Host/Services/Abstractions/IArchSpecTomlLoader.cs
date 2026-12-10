using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Abstractions;

public interface IArchSpecTomlLoader
{
    ArchSpecTomlRoot LoadFile(string path);

    ArchSpecTomlRoot Merge(ArchSpecTomlRoot root, ArchSpecTomlRoot overlay);

    IEnumerable<KeyValuePair<string, string?>> Flatten(ArchSpecTomlRoot root);
}
