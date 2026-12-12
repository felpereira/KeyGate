using Autofac;
using Autofac.Extensions.DependencyInjection;
using KeyGate.API.ErrorHandling;
using KeyGate.API.Hosting;
using KeyGate.API.Modules;
using KeyGate.API.Security;
using KeyGate.Core.Services;
using KeyGate.Core.Settings;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
{
    container.RegisterModule<RepositoryModule>();
    container.RegisterModule<ServiceModule>();
});

var section = builder.Configuration.GetSection(KeyGateOptions.SectionName);
var settings = section.Get<KeyGateOptions>() ?? new KeyGateOptions();

builder.Services.Configure<KeyGateOptions>(section);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddKeyGatePersistence(builder.Configuration);
builder.Services.AddKeyGateIdentity(settings);
builder.Services.AddKeyGateOpenIddict(settings, builder.Environment.IsDevelopment());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentActor, CurrentActor>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddAdminPolicy();
builder.Services.AddHostedService<SeedingHostedService>();
builder.Services.AddControllers();
builder.Services.AddRazorPages();

var app = builder.Build();

app.UseExceptionHandler();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapRazorPages();

await app.RunAsync();

/// <summary>Entry point, public so integration tests can host the service.</summary>
public partial class Program;
