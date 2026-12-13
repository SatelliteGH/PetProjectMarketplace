using Microsoft.AspNetCore.Http;
using PetProject.API.Common;
using PetProject.API.Infrastructure.Authentication;

namespace PetProject.Tests.Infrastructure.Authentication;

[TestFixture]
public sealed class SignalRAccessTokenTests
{
    [Test]
    public void FromQuery_WhenPathIsHubAndTokenIsPresent_ReturnsToken()
    {
        DefaultHttpContext context = CreateContext("/hubs/orders/negotiate", "?access_token=abc");

        string? accessToken = SignalRAccessToken.FromQuery(context.Request, ApiRoutes.OrderHub);

        Assert.That(accessToken, Is.EqualTo("abc"));
    }


    [Test]
    public void FromQuery_WhenPathIsNotHub_ReturnsNull()
    {
        DefaultHttpContext context = CreateContext("/api/orders", "?access_token=abc");

        string? accessToken = SignalRAccessToken.FromQuery(context.Request, ApiRoutes.OrderHub);

        Assert.That(accessToken, Is.Null);
    }


    [Test]
    public void FromQuery_WhenTokenIsMissing_ReturnsNull()
    {
        DefaultHttpContext context = CreateContext("/hubs/orders/negotiate", null);

        string? accessToken = SignalRAccessToken.FromQuery(context.Request, ApiRoutes.OrderHub);

        Assert.That(accessToken, Is.Null);
    }


    [Test]
    public void FromQuery_WhenPathIsChatHubAndTokenIsPresent_ReturnsToken()
    {
        DefaultHttpContext context = CreateContext("/hubs/chat/negotiate", "?access_token=abc");

        string? accessToken = SignalRAccessToken.FromQuery(context.Request, ApiRoutes.OrderHub, ApiRoutes.ChatHub);

        Assert.That(accessToken, Is.EqualTo("abc"));
    }


    private static DefaultHttpContext CreateContext(string path, string? queryString)
    {
        DefaultHttpContext context = new();

        context.Request.Path = path;
        context.Request.QueryString = new QueryString(queryString);

        return context;
    }
}
