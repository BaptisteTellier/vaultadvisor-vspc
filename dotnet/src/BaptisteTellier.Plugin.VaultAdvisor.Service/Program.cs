using BaptisteTellier.Plugin.VaultAdvisor.Alarms;
using BaptisteTellier.Plugin.VaultAdvisor.Collecting;
using BaptisteTellier.Plugin.VaultAdvisor.Settings;
using BaptisteTellier.Plugin.VaultAdvisor.Status;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;
using BaptisteTellier.Plugin.VaultAdvisor.Vspc;
using BaptisteTellier.Plugin.VaultAdvisor.WebUi;
using Microsoft.AspNetCore.Authorization;
using Veeam.VSPC.Plugin.SDK.Alarms;
using Veeam.VSPC.Plugin.SDK.Auth;
using Veeam.VSPC.Plugin.SDK.Configuration;
using Veeam.VSPC.Plugin.SDK.Data;
using Veeam.VSPC.Plugin.SDK.Hosting;
using Veeam.VSPC.Plugin.SDK.Scheduling;
using Veeam.VSPC.Plugin.SDK.Scoping;
using Veeam.VSPC.Plugin.SDK.Settings;
using Veeam.VSPC.Plugin.SDK.Status;
using Veeam.VSPC.Plugin.SDK.WebUi;

const string portalAdministratorOnly = "PortalAdministratorOnly";

var builder = WebApplication.CreateBuilder(args);

// The host: port, registration with VSPC, mutual TLS, logs and the typed clients of the VSPC services.
builder.AddVspcPlugin();

builder.Services.AddPluginSettings<AdvisorSettings>();
builder.Services.AddPluginSettingsConfigurationPart<AdvisorSettings>();

// The machines, the vaults and the usage of each day: a SQLite file in the data directory of the plugin.
builder.Services.AddVspcPluginSqliteDb<AdvisorDbContext>(options => options.DatabaseFileName = "vaultadvisor.db");

builder.Services.AddSingleton<IVspcSource, VspcSource>();
builder.Services.AddSingleton<Collector>();
builder.Services.AddSingleton<AdvisorQueries>();

// Not the interval of the runs, which the administrator sets in the plugin: how often the job looks at it.
builder.Services.AddPluginJob<CollectJob>(TimeSpan.FromMinutes(5), initialDelay: TimeSpan.FromSeconds(30));

builder.Services.AddSingleton<IPluginAlarmTemplateSource, VaultAlarms>();
builder.Services.AddSingleton<VaultAlarmPublisher>();
builder.Services.AddSingleton<IPluginStatusSource, AdvisorStatusSource>();

builder.Services.AddAdvisorWebUi();
builder.Services.AddVspcPluginRestConventions(typeof(WebUiRegistration).Assembly);

// VSPC does not check the role of the user, and the plugin shows every company and what the provider earns. So this policy
// is what keeps every other role away.
builder.Services.AddAuthorization(options => options.AddPolicy(
    portalAdministratorOnly,
    new AuthorizationPolicyBuilder(VspcUserAuthenticationOptions.DefaultScheme)
        .RequireAuthenticatedUser()
        .AddRequirements(new PluginOwnerScopeRequirement())
        .RequireRole(nameof(VspcUserRole.Administrator))
        .Build()));

var app = builder.Build();

// VSPC calls the service endpoints and fetches the package files itself. Only a call that it forwards for a browser
// carries X-Forwarded-For. The REST specification does not expose these paths; this is the second lock on that door.
app.Use(async (context, next) =>
{
    if (context.Request.Headers.ContainsKey("X-Forwarded-For")
        && (context.Request.Path.StartsWithSegments("/api/v1/service") || context.Request.Path.StartsWithSegments("/content")))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

app.UseVspcPluginRestConventions();
app.UseVspcPlugin();
app.MapControllers().RequireAuthorization(portalAdministratorOnly);

app.RunVspcPlugin(args);
