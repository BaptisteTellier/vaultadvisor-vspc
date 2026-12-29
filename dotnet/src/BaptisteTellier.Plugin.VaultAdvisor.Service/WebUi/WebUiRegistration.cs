using BaptisteTellier.Plugin.VaultAdvisor.WebUi.Api;

namespace BaptisteTellier.Plugin.VaultAdvisor.WebUi;

/// <summary>Registers the classes behind the generated controllers, and marks their assembly.</summary>
public static class WebUiRegistration
{
    public static IServiceCollection AddAdvisorWebUi(this IServiceCollection services)
    {
        services.AddScoped<OverviewControllerImpl>();
        services.AddScoped<OpportunitiesControllerImpl>();
        services.AddScoped<TenantsControllerImpl>();
        services.AddScoped<VaultsControllerImpl>();
        services.AddScoped<SimulatorControllerImpl>();
        services.AddScoped<SettingsControllerImpl>();
        services.AddScoped<AboutControllerImpl>();
        return services;
    }
}
