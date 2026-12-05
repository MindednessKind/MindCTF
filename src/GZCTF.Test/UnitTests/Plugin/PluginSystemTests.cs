using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GZCTF.Services.Plugin;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MindCTF.Plugins;
using Xunit;

namespace GZCTF.Test.UnitTests.Plugin;

public sealed class PluginSystemTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "mindctf-plugin-test-" + Guid.NewGuid().ToString("N"));

    public PluginSystemTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, true);
        }
        catch
        {
            // Best effort cleanup of the temporary plugin directory.
        }
    }

    [Fact]
    public void StateStoreDefaultsToEnabledAndPersists()
    {
        var path = Path.Combine(_root, "state.json");
        var store = new PluginStateStore(path);

        Assert.True(store.IsEnabled("sample.webhook"));

        store.SetEnabled("sample.webhook", false);

        Assert.False(store.IsEnabled("sample.webhook"));
        Assert.True(store.IsEnabled("another.plugin"));

        var reloaded = new PluginStateStore(path);
        Assert.False(reloaded.IsEnabled("sample.webhook"));
    }

    [Fact]
    public void LoadsSamplePluginAndRegistersHandlers()
    {
        var source = Path.Combine(AppContext.BaseDirectory, "MindCTF.Plugins.Sample.dll");
        Assert.True(File.Exists(source), $"Sample plugin was not copied to {source}.");

        var pluginDirectory = Path.Combine(_root, "plugins");
        var packageDirectory = Path.Combine(pluginDirectory, "SampleWebhook");
        Directory.CreateDirectory(packageDirectory);
        File.Copy(source, Path.Combine(packageDirectory, Path.GetFileName(source)));

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Plugin:Directory"] = pluginDirectory
            })
            .Build();

        var registry = new PluginHandlerRegistry();
        var state = new PluginStateStore(Path.Combine(_root, "state.json"));
        var manager = new PluginManager(configuration, state, registry);

        manager.Load();

        var plugin = Assert.Single(manager.Plugins);
        Assert.Equal("sample.webhook", plugin.Id);
        Assert.True(plugin.Loaded, plugin.Error);

        var services = new ServiceCollection();
        manager.ConfigureServices(services);

        Assert.True(plugin.ServicesRegistered, plugin.Error);
        Assert.Single(registry.Snapshot());

        manager.RegisterApplicationParts(services);
        using var provider = services.BuildServiceProvider();
        var parts = provider.GetRequiredService<ApplicationPartManager>();
        Assert.Contains(parts.ApplicationParts.OfType<AssemblyPart>(),
            part => part.Assembly == plugin.Assembly);
    }

    [Fact]
    public async Task EventBusDispatchesOnlyWhenPluginIsEnabled()
    {
        var state = new PluginStateStore(Path.Combine(_root, "state.json"));
        var registry = new PluginHandlerRegistry();
        var handler = new RecordingHandler();
        registry.Add(new PluginHandlerRegistration("test.plugin", _ => handler));

        await using var provider = new ServiceCollection().BuildServiceProvider();
        var bus = new PluginEventBus(
            provider.GetRequiredService<IServiceScopeFactory>(),
            registry,
            state,
            NullLogger<PluginEventBus>.Instance);

        await bus.PublishAsync(new UserRegisteredEvent { UserId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(1, handler.Count);

        state.SetEnabled("test.plugin", false);
        await bus.PublishAsync(new UserRegisteredEvent { UserId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(1, handler.Count);
    }

    private sealed class RecordingHandler : IPluginEventHandler
    {
        public int Count { get; private set; }

        public Task OnUserRegisteredAsync(UserRegisteredEvent pluginEvent,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return Task.CompletedTask;
        }
    }
}
