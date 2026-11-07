using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Categories.GetCategories;

public static class GetCategoriesEndpoint
{
    public static void MapGetCategoriesEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/categories", GetCategories)
           .WithTags(ApiRouteTags.Categories)
           .WithSummary(nameof(GetCategories).ToDisplayName());
    }


    private static async Task<IResult> GetCategories(GetCategoriesHandler handler,
                                                     CancellationToken cancellationToken)
    {
        IReadOnlyList<CategoryResponse> categories = await handler.Handle(cancellationToken);

        return Results.Ok(categories);
    }
}