using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Domain.Exceptions;

public sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext,
                                                Exception exception,
                                                CancellationToken cancellationToken)
    {
        (int StatusCode, string Title, string? Detail) error = ParseException(exception);

        LogException(httpContext, exception, error.StatusCode);

        httpContext.Response.StatusCode = error.StatusCode;

        ProblemDetails problemDetails = new()
        {
            Status = error.StatusCode,
            Title = error.Title,
            Detail = error.Detail,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = httpContext.TraceIdentifier
            }
        };

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }


    private static (int, string, string?) ParseException(Exception exception)
    {
        return exception switch
        {
            ProductNotFoundException => (StatusCodes.Status404NotFound,
                                         "Product not found",
                                         "The requested product does not exist."),

            ProductInsufficientStockException stockException => (StatusCodes.Status409Conflict,
                                                                 "Insufficient product stock.",
                                                                 $"Not enough product stock. Available: {stockException.Current}," +
                                                                 $" requested: {stockException.Requested}"),

            CategoryNotFoundException => (StatusCodes.Status404NotFound,
                                          "Category not found",
                                          "The requested category does not exist."),

            CartNotFoundException => (StatusCodes.Status404NotFound,
                                      "Cart not found",
                                      "The requested cart does not exist."),

            DefaultCartAlreadyExistsException => (StatusCodes.Status409Conflict,
                                                  "Default cart already exists",
                                                  "Another default cart already exists for this buyer."),

            CartItemNotFoundException => (StatusCodes.Status404NotFound,
                                          "Cart item not found",
                                          "The requested cart item does not exist."),

            CartItemAlreadyExistsException => (StatusCodes.Status409Conflict,
                                               "Cart item already exists",
                                               "The target cart already contains this product."),

            CartModifiedConcurrentlyException => (StatusCodes.Status409Conflict,
                                                  "Cart was modified concurrently",
                                                  "The cart was changed by another request. Fetch the cart again " +
                                                  "and retry."),

            ProductOwnershipException => (StatusCodes.Status403Forbidden,
                                          "Forbidden",
                                          "You cannot modify this product."),

            OrderItemNotFoundException => (StatusCodes.Status404NotFound,
                                           "Order item not found",
                                           "The requested order item does not exist."),

            OrderNotFoundException => (StatusCodes.Status404NotFound,
                                       "Order not found",
                                       "The requested order does not exist."),

            NotificationNotFoundException => (StatusCodes.Status404NotFound,
                                              "Notification not found",
                                              "The requested notification does not exist."),

            ConversationNotFoundException => (StatusCodes.Status404NotFound,
                                               "Conversation not found",
                                               "The requested conversation does not exist."),

            ChatSellerNotFoundException => (StatusCodes.Status404NotFound,
                                            "Seller not found",
                                            "The requested seller does not exist."),

            SelfConversationNotAllowedException => (StatusCodes.Status400BadRequest,
                                                    "Self conversation not allowed",
                                                    "You cannot create a conversation with yourself."),

            ChatMessageIdempotencyConflictException => (StatusCodes.Status409Conflict,
                                                        "Idempotency key reused",
                                                        "The clientMessageId was already used for a different message."),

            InvalidCursorException => (StatusCodes.Status400BadRequest,
                                       "Invalid cursor",
                                       "The pagination cursor is malformed."),

            InvalidOrderItemStatusTransitionException transitionException => (StatusCodes.Status409Conflict,
                                                                              "Invalid order item status transition",
                                                                              $"Cannot change order item status from " +
                                                                              $"{transitionException.Current} to " +
                                                                              $"{transitionException.Target}."),

            SellerProfileNotFoundException => (StatusCodes.Status403Forbidden,
                                               "Forbidden",
                                               "Seller profile was not found."),

            UserAlreadyExistsException => (StatusCodes.Status409Conflict,
                                           "User already exists",
                                           "A user with this email already exists."),

            UserNotFoundException => (StatusCodes.Status404NotFound,
                                      "User not found",
                                      "The requested user does not exist."),

            InvalidCredentialsException => (StatusCodes.Status401Unauthorized,
                                            "Invalid credentials",
                                            "Email or password is incorrect."),

            RegistrationRoleNotAllowedException => (StatusCodes.Status403Forbidden,
                                                    "Registration role not allowed",
                                                    "The requested registration role is not allowed."),

            RegistrationRoleNotFoundException registrationException => (StatusCodes.Status404NotFound,
                                                                        "Registration role not found",
                                                                        registrationException.Message),

            _ => (StatusCodes.Status500InternalServerError,
                  "Internal server error",
                  null)
        };
    }


    private void LogException(HttpContext httpContext, Exception exception, int statusCode)
    {
        switch (exception)
        {
            case CategoryNotFoundException categoryException:
                logger.LogInformation("Category {CategoryId} was not found", categoryException.CategoryId);
                break;


            case InvalidCredentialsException invalidCredentialsException:
                logger.LogInformation("Failed login attempt for {Email}", invalidCredentialsException.Email);
                break;

            default:
                if (statusCode >= StatusCodes.Status500InternalServerError)
                {
                    logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                }

                break;
        }
    }
}