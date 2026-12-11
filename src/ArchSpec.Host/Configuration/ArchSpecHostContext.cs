namespace ArchSpec.Host.Configuration;

public sealed class ArchSpecHostContext
{
    public required string DefaultSpecDirectory { get; init; }

    public required string ProductTitle { get; init; }
}
