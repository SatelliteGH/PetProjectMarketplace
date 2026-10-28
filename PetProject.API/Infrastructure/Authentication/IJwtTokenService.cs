namespace PetProject.API.Infrastructure.Authentication;

public interface IJwtTokenService
{
    string CreateToken(int userId);
}