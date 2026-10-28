using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PetProject.API.Domain.Exceptions;

public class SellerProfileNotFoundException : Exception;

public sealed class UserAlreadyExistsException : Exception;

public sealed class RegistrationRoleNotAllowedException : Exception;

public sealed class RegistrationRoleNotFoundException(string roleName)
    : Exception($"Registration role '{roleName}' was not found.");

public class CategoryNotFoundException : Exception;

public sealed class CategoryAlreadyExistsException : Exception;

public sealed class ProductNotFoundException : Exception;

public sealed class ProductOwnershipException : Exception;

public sealed class InvalidCredentialsException : Exception;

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
}