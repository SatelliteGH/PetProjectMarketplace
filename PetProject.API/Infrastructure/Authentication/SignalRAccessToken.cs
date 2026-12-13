namespace PetProject.API.Infrastructure.Authentication;

public static class SignalRAccessToken
{
    private const string QueryParameterName = "access_token";


    public static string? FromQuery(HttpRequest request, params string[] hubPaths)
    {
        string? accessToken = request.Query[QueryParameterName];

        return !string.IsNullOrEmpty(accessToken) && hubPaths.Any(hubPath => request.Path.StartsWithSegments(hubPath))
                   ? accessToken
                   : null;
    }
}
