using ArchSpec.Execution.Runtime;
using ArchSpec.Host.Services.Loading;

using ArchSpec.Compiler.Contract;

namespace ArchSpec.Host.Services.Platform;

public sealed class HostReportFieldOptionsCache(IFieldOptionsCache inner) : IReportFieldOptionsCache
{
    public Task<IReadOnlyList<string>> GetOrLoadAsync(
        string cacheKey,
        Func<CancellationToken, Task<IReadOnlyList<string>>> loader,
        CancellationToken cancellationToken = default) =>
        inner.GetOrLoadAsync(cacheKey, loader, cancellationToken);
}
