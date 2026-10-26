namespace PetProject.API.Features.Categories.GetCategories;

public static class GetCategoriesEndpoint
{
    public static void MapGetCategoriesEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/categories", GetCategories);
    }


    private static async Task<IResult> GetCategories(GetCategoriesHandler handler,
                                                     CancellationToken cancellationToken)
    {
        IReadOnlyList<CategoryResponse> categories = await handler.Handle(cancellationToken);

        return Results.Ok(categories);
    }
}