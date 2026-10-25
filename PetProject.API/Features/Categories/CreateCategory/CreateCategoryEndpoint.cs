using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PetProject.API.Features.Categories.CreateCategory;

public static class CreateCategoryEndpoint
{
    public static void MapCreateCategoryEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/categories", CreateCategory);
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
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return Results.Conflict(new
            {
                message = "Category with the same name already exists."
            });
        }
    }


    // TODO: Extract own exception handler
    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Categories_Name"
                })
                return true;
        }

        return false;
    }
}