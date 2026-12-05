using GZCTF.Services.Plugin;
using Microsoft.AspNetCore.Mvc;
using MindCTF.Plugins;

namespace GZCTF.Extensions.Startup;

internal static class PluginExtension
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// Loads plugins, registers the plugin infrastructure and exposes plugin
        /// controllers through MVC.
        /// </summary>
        internal void AddPluginSystem()
        {
            var configuration = builder.Configuration;

            var stateFile = configuration["Plugin:StateFile"];
            stateFile = string.IsNullOrWhiteSpace(stateFile)
                ? Path.Combine(Path.GetFullPath(PathHelper.Base), "plugin-state.json")
                : Path.GetFullPath(stateFile, AppContext.BaseDirectory);

            var stateStore = new PluginStateStore(stateFile);
            var handlerRegistry = new PluginHandlerRegistry();
            var manager = new PluginManager(configuration, stateStore, handlerRegistry);

            manager.Load();
            manager.ConfigureServices(builder.Services);
            manager.RegisterApplicationParts(builder.Services);

            builder.Services.AddSingleton(stateStore);
            builder.Services.AddSingleton(handlerRegistry);
            builder.Services.AddSingleton(manager);
            builder.Services.AddSingleton<IPluginEventBus, PluginEventBus>();
            builder.Services.AddHostedService<PluginHostedService>();

            builder.Services.AddScoped<PluginGateFilter>();
            builder.Services.Configure<MvcOptions>(options => options.Filters.AddService<PluginGateFilter>());
        }
    }
}
