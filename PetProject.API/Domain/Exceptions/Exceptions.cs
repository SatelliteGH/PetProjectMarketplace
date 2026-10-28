namespace PetProject.API.Domain.Exceptions;

public class SellerProfileNotFoundException : Exception;

public sealed class UserAlreadyExistsException : Exception;

public sealed class RegistrationRoleNotAllowedException : Exception;

public sealed class RegistrationRoleNotFoundException(string roleName)
    : Exception($"Registration role '{roleName}' was not found.");