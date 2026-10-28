namespace PetProject.API.Infrastructure.Authorization;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddAuthorizationWithPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
                .AddPolicy(PermissionCodes.ProductsCreate, policy =>
                 {
                     policy.RequireAuthenticatedUser();
                     policy.AddRequirements(new PermissionRequirement(PermissionCodes.ProductsCreate));
                 })
                .AddPolicy(PermissionCodes.ProductsEditOwn, policy =>
                 {
                     policy.RequireAuthenticatedUser();
                     policy.AddRequirements(new PermissionRequirement(PermissionCodes.ProductsEditOwn));
                 });

        return services;
    }
}