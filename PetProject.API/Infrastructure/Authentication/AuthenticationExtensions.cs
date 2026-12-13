using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PetProject.API.Common;

namespace PetProject.API.Infrastructure.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection App_AddJwtAuthentication(this IServiceCollection services,
                                                          IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection(JwtOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.SecretKey),
                          "JWT secret key is required.")
                .Validate(options => options.SecretKey.Length >= 32,
                          "JWT secret key must contain at least 32 characters.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer),
                          "JWT issuer is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
                          "JWT audience is required.")
                .Validate(options => options.ExpirationMinutes > 0,
                          "JWT expiration must be positive.")
                .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtOptions>>((jwtBearerOptions, optionsAccessor) =>
                 {
                     JwtOptions options = optionsAccessor.Value;

                     jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
                     {
                         ValidateIssuer = true,
                         ValidIssuer = options.Issuer,

                         ValidateAudience = true,
                         ValidAudience = options.Audience,

                         ValidateIssuerSigningKey = true,
                         IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SecretKey)),

                         ValidateLifetime = true,
                         ClockSkew = TimeSpan.FromSeconds(30)
                     };

                     jwtBearerOptions.Events = new JwtBearerEvents
                     {
                         OnMessageReceived = context =>
                         {
                             string? accessToken = SignalRAccessToken.FromQuery(context.Request,
                                                                              ApiRoutes.OrderHub,
                                                                              ApiRoutes.ChatHub);

                             if (accessToken is not null)
                                 context.Token = accessToken;

                             return Task.CompletedTask;
                         }
                     };
                 });
        return services;
    }
}