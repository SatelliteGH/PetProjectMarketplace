namespace PetProject.API.Domain.Exceptions;

public class SellerProfileNotFoundException : Exception;

public sealed class UserAlreadyExistsException : Exception;

public sealed class RegistrationRoleNotAllowedException : Exception;

public sealed class RegistrationRoleNotFoundException(string roleName)
    : Exception($"Registration role '{roleName}' was not found.");

public class CategoryNotFoundException : Exception;

public sealed class ProductNotFoundException : Exception;

public sealed class ProductOwnershipException : Exception;

public sealed class InvalidCredentialsException : Exception;