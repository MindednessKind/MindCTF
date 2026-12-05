using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Returns 404 for controllers that belong to a plugin disabled at runtime.
/// </summary>
internal sealed class PluginGateFilter(PluginManager manager, PluginStateStore stateStore)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is ControllerActionDescriptor descriptor
            && manager.TryGetPluginId(descriptor.ControllerTypeInfo.Assembly, out var pluginId)
            && !stateStore.IsEnabled(pluginId))
        {
            context.Result = new NotFoundResult();
            return;
        }

        await next();
    }
}
