using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Users.RegisterUser;

public sealed class RegisterUserHandler(AppDbContext dbContext,
                                        IPasswordHasher<User> passwordHasher)
{
    public async Task<int> Handle(RegisterUserRequest request,
                                  CancellationToken cancellationToken = default)
    {
        string email = request.Email.Trim().ToLowerInvariant();

        bool emailExists = await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);

        if (emailExists)
        {
            throw new UserAlreadyExistsException();
        }

        string roleName = request.Role.Trim().ToLowerInvariant() switch
        {
            "buyer" => "Buyer",
            "seller" => "Seller",
            _ => throw new RegistrationRoleNotAllowedException()
        };

        Role? role = await dbContext.Roles.SingleOrDefaultAsync(role => role.Name == roleName, cancellationToken);

        if (role is null)
        {
            throw new RegistrationRoleNotFoundException(roleName);
        }

        User user = new()
        {
            Email = email,
            RoleId = role.Id,
            Role = role
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        if (roleName == "Seller")
        {
            user.SellerProfile = new SellerProfile
            {
                StoreName = request.StoreName!.Trim(),
                User = user
            };
        }

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}

public sealed class UserAlreadyExistsException : Exception;

public sealed class RegistrationRoleNotAllowedException : Exception;

public sealed class RegistrationRoleNotFoundException(string roleName)
    : Exception($"Registration role '{roleName}' was not found.");