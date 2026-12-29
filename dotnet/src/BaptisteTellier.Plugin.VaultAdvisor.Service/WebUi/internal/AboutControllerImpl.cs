using Veeam.VSPC.Plugin.SDK.Hosting;
using Veeam.VSPC.Plugin.SDK.WebUi;
using Latest = BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api.v_latest.Models;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

public sealed class AboutControllerImpl : CVeeamControllerImplementationBase
{
    private readonly IVspcPluginContext _plugin;

    public AboutControllerImpl(IVspcPluginContext plugin) => _plugin = plugin;

    public Task<VeeamActionResult<Latest.PluginAbout>> GetAbout() =>
        Task.FromResult<VeeamActionResult<Latest.PluginAbout>>(new Latest.PluginAbout(_plugin.Manifest.Version));
}
