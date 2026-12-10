using ArchSpec.Abstractions.Plugins;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyProduct.ArchSpec;

public sealed class MyProductArchSpecPlugin : IArchSpecPlugin
{
    public string Id => "my_product";

    public string DisplayName => "My product ArchSpec extensions";

    public PluginTier Tier => PluginTier.Product;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void RegisterContributors(IArchSpecContributorRegistry registry)
    {
        registry.AddExtensionBlock(new ExtensionBlockContributorDescriptor(
            Id,
            "buttons",
            ["Card"],
            ["label", "action"]));
    }
}
