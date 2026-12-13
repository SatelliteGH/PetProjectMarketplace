using Microsoft.EntityFrameworkCore;
using Npgsql;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Domain.Exceptions;

public class SellerProfileNotFoundException : Exception;

public sealed class UserAlreadyExistsException : Exception;

public sealed class UserNotFoundException : Exception;

public sealed class RegistrationRoleNotAllowedException : Exception;

public sealed class RegistrationRoleNotFoundException(string roleName)
    : Exception($"Registration role '{roleName}' was not found.");

public class CategoryNotFoundException(int categoryId) : Exception
{
    public int CategoryId { get; } = categoryId;
}

public sealed class CategoryAlreadyExistsException(string categoryName) : Exception
{
    public string CategoryName { get; } = categoryName;
}

public sealed class ProductNotFoundException : Exception;

public sealed class ProductInsufficientStockException(int current, int requested) : Exception
{
    public int Current { get; } = current;
    public int Requested { get; } = requested;
}

public sealed class ProductOwnershipException : Exception;

public sealed class InvalidCredentialsException(string email) : Exception
{
    public string Email { get; } = email;
}

public static class ExceptionExtensions
{
    public static bool IsUniqueViolation(this DbUpdateException dbException)
    {
        for (Exception? current = dbException; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                return true;
        }

        return false;
    }


    public static bool IsUniqueViolation(this DbUpdateException exception, string constraintName)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgresException &&
                postgresException.ConstraintName == constraintName)
                return true;
        }

        return false;
    }
}

public sealed class CartNotFoundException : Exception;

public sealed class DefaultCartAlreadyExistsException(int buyerId) : Exception
{
    public int BuyerId { get; } = buyerId;
}

public sealed class CartItemNotFoundException : Exception;

public sealed class CartItemAlreadyExistsException : Exception;

public sealed class CartModifiedConcurrentlyException : Exception;

public sealed class OrderItemNotFoundException : Exception;

public sealed class OrderNotFoundException : Exception;

public sealed class NotificationNotFoundException : Exception;

public sealed class ConversationNotFoundException : Exception;

public sealed class ChatSellerNotFoundException : Exception;

public sealed class SelfConversationNotAllowedException : Exception;

public sealed class ChatMessageIdempotencyConflictException : Exception;

public sealed class InvalidCursorException : Exception;

public sealed class InvalidOrderItemStatusTransitionException(OrderStatus current, OrderStatus target) : Exception
{
    public OrderStatus Current { get; } = current;

    public OrderStatus Target { get; } = target;
}