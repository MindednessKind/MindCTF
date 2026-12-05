# MindCTF Plugin System

MindCTF can load .NET plugins at startup. A plugin is a normal class library that
references `MindCTF.Plugins.Abstractions.dll` and implements `IGZCTFPlugin`.

Plugins are **trusted in-process code**. They run with the same permissions as the
server, so only install plugins you have reviewed. The host does not sandbox plugins.

## Extension points

- **Event hooks** — receive flag submission, challenge solve and user registration events.
- **Services and background tasks** — register anything in DI, including `IHostedService`.
- **Custom HTTP endpoints** — MVC controllers in the plugin assembly are discovered by the host.
- **Administration UI** — plugins are listed under *Admin → Plugins* and can be enabled or disabled.

## Directory layout

Plugins are loaded from `plugins/` next to `GZCTF.dll` by default. Each immediate
subdirectory is one plugin package. Loose DLLs in the plugin root are also accepted.

```
plugins/
└── SampleWebhook/
    ├── MindCTF.Plugins.Sample.dll
    ├── MindCTF.Plugins.Sample.deps.json
    └── MindCTF.Plugins.Sample.pdb
```

Do **not** copy `MindCTF.Plugins.Abstractions.dll` or `GZCTF.dll` into plugin folders.
The host always provides those assemblies, so type identity stays consistent.

Configuration keys:

| Key | Default | Description |
| --- | --- | --- |
| `Plugin:Directory` | `<app>/plugins` | Directory scanned for plugins. |
| `Plugin:StateFile` | `<files>/plugin-state.json` | Where enabled/disabled state is stored. |

Environment variables use the host prefix, for example
`GZCTF_Plugin__Directory=/opt/mindctf/plugins`.

## Writing a plugin

Create a class library targeting the same .NET version as the host and reference the
abstractions project (or DLL):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <ProjectReference Include="..\MindCTF.Plugins.Abstractions\MindCTF.Plugins.Abstractions.csproj" />
  </ItemGroup>
</Project>
```

Implement the entry point:

```csharp
using Microsoft.Extensions.DependencyInjection;

public sealed class MyPlugin : IGZCTFPlugin
{
    public PluginMetadata Metadata => new()
    {
        Id = "my.plugin",              // lowercase letters, digits, . _ -
        Name = "My Plugin",
        Version = "1.0.0",
        Author = "Example",
        Description = "Does something useful."
    };

    public void ConfigureServices(IServiceCollection services, IPluginContext context)
    {
        // Any DI registration is supported.
        services.AddHostedService<MyBackgroundService>();

        // Receive host events. The handler supports constructor injection.
        context.AddEventHandler<MyEventHandler>();
    }
}
```

Event handler:

```csharp
public sealed class MyEventHandler(ILogger<MyEventHandler> logger) : IPluginEventHandler
{
    public Task OnChallengeSolvedAsync(ChallengeSolvedEvent e, CancellationToken token = default)
    {
        logger.LogInformation("{Team} solved {Challenge} in game {Game}.",
            e.TeamName, e.ChallengeTitle, e.GameId);
        return Task.CompletedTask;
    }

    public Task OnSubmissionCheckedAsync(SubmissionCheckedEvent e, CancellationToken token = default) =>
        Task.CompletedTask;

    public Task OnUserRegisteredAsync(UserRegisteredEvent e, CancellationToken token = default) =>
        Task.CompletedTask;
}
```

Custom HTTP endpoint (controllers are discovered automatically):

```csharp
[ApiController]
[Route("api/plugins/my-plugin")]
public sealed class MyController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok("hello from my.plugin");
}
```

Plugin endpoints have no built-in authorization. Add `[RequireAdmin]` from
`GZCTF.Middlewares` if the endpoint should be administrator-only (this requires a
reference to the host project), or implement your own authentication. The host
assembly is always resolved from the server, so the plugin must not ship its own copy.

The plugin also receives:

- `context.PluginDirectory` — where the plugin was loaded from.
- `context.DataDirectory` — a writable directory under `files/plugins/<id>/`.
- `context.Configuration` — the host configuration.
- `IGZCTFPlugin.InitializeAsync` / `ShutdownAsync` — optional lifetime hooks.

## Build and install

```bash
dotnet build src/MindCTF.Plugins.Sample/MindCTF.Plugins.Sample.csproj -c Release
mkdir -p <app>/plugins/SampleWebhook
cp src/MindCTF.Plugins.Sample/bin/Release/net11.0/MindCTF.Plugins.Sample.dll \
   src/MindCTF.Plugins.Sample/bin/Release/net11.0/MindCTF.Plugins.Sample.deps.json \
   <app>/plugins/SampleWebhook/
```

Copy the plugin's `.deps.json` together with its DLL: the host uses it to resolve
private dependencies. If the plugin has third-party dependencies, copy those DLLs too.
You can omit `MindCTF.Plugins.Abstractions.dll` and `GZCTF.dll` if your build output
contains them; the host always provides those.

Restart the server. The plugin appears under **Admin → Plugins**.

Building the host normally also copies the sample plugin to
`bin/<Configuration>/net11.0/plugins/SampleWebhook/` automatically.

## Enabling and disabling

The enabled state is persisted in `Plugin:StateFile`.

- For plugins that were enabled at startup, event hooks and plugin HTTP endpoints are
  gated immediately when disabled, and work again when re-enabled.
- A plugin that was **disabled at startup** has not registered its services, background
  tasks, event handlers or MVC controllers yet. Enabling it requires a **server restart**.
- Removing a plugin DLL requires a restart; the assembly is not unloaded at runtime.
- Disabling a plugin does not stop hosted services it registered at startup. Restart the
  server if a background task must stop.

## Outbound webhook example

The bundled sample plugin posts events when `SampleWebhook:Url` is configured:

```bash
GZCTF_SampleWebhook__Url=https://example.com/hook dotnet GZCTF.dll
```

Payload:

```json
{
  "type": "challenge.solved",
  "occurredAt": "2026-01-01T00:00:00Z",
  "payload": { "gameId": 1, "teamName": "...", "challengeTitle": "...", "...": "..." }
}
```

## Limitations

- In-process plugins cannot be sandboxed. Treat them as part of the server.
- Assemblies are not hot-reloaded. Install, update or remove a plugin, then restart.
- A disabled plugin's already-registered hosted services keep running until restart.
- Plugins target the same .NET major version as the host (`net11.0`).
