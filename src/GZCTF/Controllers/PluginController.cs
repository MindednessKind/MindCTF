using System.Net.Mime;
using GZCTF.Middlewares;
using GZCTF.Models.Request.Admin;
using GZCTF.Services.Plugin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace GZCTF.Controllers;

/// <summary>
/// Plugin administration APIs
/// </summary>
[RequireAdmin]
[ApiController]
[Route("api/admin/plugins")]
[Produces(MediaTypeNames.Application.Json)]
[ProducesResponseType(typeof(RequestResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(RequestResponse), StatusCodes.Status403Forbidden)]
public class PluginController(IServiceProvider services) : ControllerBase
{
    private PluginManager Manager => services.GetRequiredService<PluginManager>();
    private PluginStateStore StateStore => services.GetRequiredService<PluginStateStore>();

    /// <summary>
    /// List installed plugins
    /// </summary>
    /// <remarks>
    /// Returns plugins discovered in the plugin directory, including plugins that failed to load.
    /// </remarks>
    /// <response code="200">Plugin list</response>
    [HttpGet]
    [ProducesResponseType(typeof(PluginInfoModel[]), StatusCodes.Status200OK)]
    public IActionResult Plugins() =>
        Ok(Manager.Plugins.Select(ToModel).ToArray());

    /// <summary>
    /// Enable or disable a plugin
    /// </summary>
    /// <remarks>
    /// Event hooks and plugin HTTP endpoints are gated immediately. Services and background
    /// tasks registered by the plugin require a server restart to start or stop.
    /// </remarks>
    /// <response code="200">Updated plugin</response>
    /// <response code="404">Plugin not found</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(PluginInfoModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RequestResponse), StatusCodes.Status404NotFound)]
    public IActionResult Update(string id, [FromBody] PluginToggleModel model)
    {
        var plugin = Manager.Plugins.FirstOrDefault(p =>
            string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

        if (plugin is null)
            return NotFound(new RequestResponse("Plugin not found.", StatusCodes.Status404NotFound));

        StateStore.SetEnabled(plugin.Id, model.Enabled);
        return Ok(ToModel(plugin));
    }

    private PluginInfoModel ToModel(PluginDescriptor plugin) =>
        new()
        {
            Id = plugin.Id,
            Name = plugin.Metadata.Name,
            Version = plugin.Metadata.Version,
            Author = plugin.Metadata.Author,
            Description = plugin.Metadata.Description,
            ProjectUrl = plugin.Metadata.ProjectUrl,
            Enabled = Manager.IsEnabled(plugin.Id),
            Loaded = plugin.Loaded,
            ServicesRegistered = plugin.ServicesRegistered,
            Error = plugin.Error,
            Directory = plugin.Directory
        };
}
