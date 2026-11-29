namespace PetProject.API.Infrastructure.Authentication;

public static class SignalRAccessToken
{
    private const string QueryParameterName = "access_token";


    public static string? FromQuery(HttpRequest request, PathString hubPath)
    {
        string? accessToken = request.Query[QueryParameterName];

        return !string.IsNullOrEmpty(accessToken) && request.Path.StartsWithSegments(hubPath)
                   ? accessToken
                   : null;
    }
}
