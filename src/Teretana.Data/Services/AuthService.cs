using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Repositories;

namespace Teretana.Data.Services;

public sealed class AuthService(
    IDbContextFactory<TeretanaDbContext> contextFactory,
    PasswordService passwordService)
{
    public async Task<UserSession?> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return null;

        await using var context = await contextFactory.CreateDbContextAsync();
        var users = new EfRepository<Entities.User>(context);
        var normalized = username.Trim().ToLower();
        var user = await users.Query().SingleOrDefaultAsync(x =>
            x.IsActive && x.Username.ToLower() == normalized);

        if (user is null || !passwordService.Verify(password, user.PasswordHash))
            return null;

        return new UserSession(user.Id, user.FullName, user.Role);
    }
}
