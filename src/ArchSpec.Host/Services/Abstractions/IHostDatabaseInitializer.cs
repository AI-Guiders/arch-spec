using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Services.Abstractions;

public interface IHostDatabaseInitializer
{
    string ResolveDatabasePath(ArchSpecTomlRoot bootstrap);

    void EnsureDatabase(string databasePath);
}
