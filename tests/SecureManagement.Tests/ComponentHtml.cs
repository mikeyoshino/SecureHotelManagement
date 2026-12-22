using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal static class ComponentHtml
{
    public static async Task<string> Render<T>(
        Dictionary<string, object?> parameters, IServiceCollection? services = null) where T : IComponent
    {
        await using var provider = (services ?? new ServiceCollection()).AddLogging().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var component = await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters));
            return System.Net.WebUtility.HtmlDecode(component.ToHtmlString());
        });
    }
}
