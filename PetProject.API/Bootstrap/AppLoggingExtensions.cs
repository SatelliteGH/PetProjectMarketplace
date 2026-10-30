using Serilog;

namespace PetProject.API.Bootstrap;

public static class AppLoggingExtensions
{
    public static WebApplicationBuilder App_AddSerilog(this WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, configuration) => configuration
                                                                .ReadFrom.Configuration(builder.Configuration)
                                                                .ReadFrom.Services(services)
                                                                .Enrich.FromLogContext());

        return builder;
    }
}