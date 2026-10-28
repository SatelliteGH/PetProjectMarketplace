using Microsoft.AspNetCore.Authorization;

namespace PetProject.API.Infrastructure.Authorization;

public sealed record PermissionRequirement(string PermissionCode) : IAuthorizationRequirement;