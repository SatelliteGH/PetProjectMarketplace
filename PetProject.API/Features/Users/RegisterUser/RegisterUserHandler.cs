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
        string email = request.Email.Trim();

        bool emailExists = await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);

        if (emailExists)
        {
            throw new UserAlreadyExistsException();
        }

        User user = new()
        {
            Email = email,
            Type = request.Type
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        if (request.Type == UserType.Seller)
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