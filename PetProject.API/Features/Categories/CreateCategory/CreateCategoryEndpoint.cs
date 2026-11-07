using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Categories.CreateCategory;

public static class CreateCategoryEndpoint
{
    public static void MapCreateCategoryEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/categories", CreateCategory)
           .WithTags(ApiRouteTags.Categories)
           .WithSummary(nameof(CreateCategory).ToDisplayName());
    }


    private static async Task<IResult> CreateCategory(CreateCategoryRequest request,
                                                      IValidator<CreateCategoryRequest> validator,
                                                      CreateCategoryHandler handler,
                                                      CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid) return Results.ValidationProblem(validationResult.ToDictionary());

        try
        {
            int categoryId = await handler.Handle(request, cancellationToken);

            return Results.Created($"/api/categories/{categoryId}", new { id = categoryId });
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new CategoryAlreadyExistsException(request.Name);
        }
    }
}