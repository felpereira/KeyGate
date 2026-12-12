using Autofac;
using Autofac.Extensions.DependencyInjection;
using KeyGate.API.ErrorHandling;
using KeyGate.API.Health;
using KeyGate.API.Hosting;
using KeyGate.API.Modules;
using KeyGate.API.Security;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
{
    container.RegisterModule<RepositoryModule>();
    container.RegisterModule<ServiceModule>();
});

var section = builder.Configuration.GetSection(KeyGateOptions.SectionName);
var settings = section.Get<KeyGateOptions>() ?? new KeyGateOptions();

settings.EnsureProductionSettings(builder.Environment.IsDevelopment());

builder.Services.Configure<KeyGateOptions>(section);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.PinSensitiveLogLevels();
builder.Services.AddKeyGatePersistence(builder.Configuration);
builder.Services.AddKeyGateDataProtection(settings);
builder.Services.AddKeyGateIdentity(settings);
builder.Services.AddKeyGateOpenIddict(settings, builder.Environment.IsDevelopment());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentActor, CurrentActor>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddExceptionHandler<OAuthExceptionHandler>();
builder.Services.AddAdminPolicy();
builder.Services.AddHostedService<SeedingHostedService>();
builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

// The handlers answer for the APIs; what they leave is a page.
app.UseExceptionHandler("/error");
// Gives the empty 401, 403, 404 and 405 answers of the administrative API a ProblemDetails body.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"), api => api.UseStatusCodePages());
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapRazorPages();
// Liveness runs no check: a database outage must not restart healthy instances.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();

/// <summary>Entry point, public so integration tests can host the service.</summary>
public partial class Program;
