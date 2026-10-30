using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Authentication;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Users.LoginUser;

public sealed class LoginUserHandler(AppDbContext dbContext,
                                     IPasswordHasher<User> passwordHasher,
                                     IJwtTokenService jwtTokenService)
{
    public async Task<LoginUserResponse> Handle(LoginUserRequest request,
                                                CancellationToken cancellationToken = default)
    {
        string email = request.Email.Trim().ToLowerInvariant();

        User? user = await dbContext.Users.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

        if (user is null)
            throw new InvalidCredentialsException(email);

        PasswordVerificationResult result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result is PasswordVerificationResult.Failed)
            throw new InvalidCredentialsException(email);

        string accessToken = jwtTokenService.CreateToken(user.Id);

        return new LoginUserResponse(accessToken);
    }
}