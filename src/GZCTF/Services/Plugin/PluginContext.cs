using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MindCTF.Plugins;

namespace GZCTF.Services.Plugin;

internal sealed class PluginContext(
    PluginDescriptor plugin,
    IConfiguration configuration,
    PluginHandlerRegistry handlerRegistry,
    string dataDirectory) : IPluginContext
{
    public string PluginId => plugin.Id;

    public string PluginDirectory => plugin.Directory;

    public string DataDirectory => dataDirectory;

    public IConfiguration Configuration => configuration;

    public void AddEventHandler<THandler>() where THandler : class, IPluginEventHandler =>
        handlerRegistry.Add(new PluginHandlerRegistration(plugin.Id,
            services => ActivatorUtilities.CreateInstance<THandler>(services)));
}
