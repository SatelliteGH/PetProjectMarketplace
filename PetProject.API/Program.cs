using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PetProject.API.Bootstrap;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Products.Observability;
using PetProject.API.Infrastructure.Authentication;
using PetProject.API.Infrastructure.Authorization;
using PetProject.API.Infrastructure.Caching;
using PetProject.API.Infrastructure.Logging;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;
using Serilog;
using StackExchange.Redis;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); });

// redis
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
    options.InstanceName = "PetProject:";
});
builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect("localhost:6379"));

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSignalR();

// jwt
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOpenTelemetry()
       .ConfigureResource(resource => resource.AddService(serviceName: "PetProject.API",
                                                          serviceVersion: "1.0.0"))
       .WithTracing(tracing => tracing.AddAspNetCoreInstrumentation()
                                      .AddHttpClientInstrumentation()
                                      .AddEntityFrameworkCoreInstrumentation()
                                      .AddSource(Telemetry.SourceName)
                                      .AddConsoleExporter())
       .WithMetrics(metrics => metrics.AddMeter(Telemetry.MeterName)
                                       //.AddAspNetCoreInstrumentation()
                                       //.AddHttpClientInstrumentation()
                                      .AddPrometheusExporter());

ActivityDurationMetrics.Initialize(ProductMetrics.DurationMetrics,
                                   CartMetrics.DurationMetrics,
                                   OrderMetrics.DurationMetrics);

builder.App_AddSerilog();                                         // own
builder.Services.App_AddJwtAuthentication(builder.Configuration); // own
builder.Services.App_AddAuthorizationWithPolicies();              // own

builder.Services.App_AddApplicationServices();  // own
builder.Services.App_AddOpenApiConfiguration(); // own

WebApplication app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseMiddleware<UserLoggingContextMiddleware>();
app.UseAuthorization();

app.App_MapApplicationEndpoints(); // own
app.App_DevelopmentOptions();      // own


app.MapPrometheusScrapingEndpoint();

app.Run();