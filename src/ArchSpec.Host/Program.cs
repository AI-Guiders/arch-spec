using ArchSpec.Host.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseStaticWebAssets();

_ = await builder.AddArchSpecHostAsync();

var app = builder.Build();

var vizRegistry = app.Services.GetRequiredService<global::ArchSpec.Composition.Plugins.VizPluginRegistry>();
var vizLogger = app.Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
    .CreateLogger("ArchSpec.VisualizationPluginRegistry");
vizRegistry.SilentFallback += message => vizLogger.LogWarning("{Message}", message);

app.UseArchSpecHost();
app.Run();
