using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Users.UpdateDisplayName;

public sealed class UpdateDisplayNameHandler(AppDbContext dbContext)
{
    public async Task Handle(int userId,
                             UpdateDisplayNameRequest request,
                             CancellationToken cancellationToken)
    {
        User? user = await dbContext.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

        if (user is null)
            throw new UserNotFoundException();

        user.DisplayName = request.DisplayName.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
