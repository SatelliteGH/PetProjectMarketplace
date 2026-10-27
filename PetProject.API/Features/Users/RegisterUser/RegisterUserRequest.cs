using PetProject.API.Domain.Users;

namespace PetProject.API.Features.Users.RegisterUser;

public sealed record RegisterUserRequest(string Email,
                                         string Password,
                                         string Role,
                                         string? StoreName);