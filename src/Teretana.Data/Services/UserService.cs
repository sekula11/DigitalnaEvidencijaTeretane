using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Repositories;

namespace Teretana.Data.Services;

public sealed class UserService(
    IDbContextFactory<TeretanaDbContext> contextFactory,
    PasswordService passwordService)
{
    public async Task<IReadOnlyList<UserRow>> GetAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        return await context.Users.AsNoTracking().OrderBy(x => x.FullName)
            .Select(x => new UserRow(x.Id, x.Username, x.FullName, x.Role, x.IsActive)).ToListAsync();
    }

    public async Task AddAsync(string username, string fullName, string password,
        UserRole role, UserRole actorRole)
    {
        RolePermissions.EnsureCanManageUsers(actorRole);
        username = username.Trim().ToLowerInvariant();
        fullName = fullName.Trim();
        if (username.Length < 3) throw new BusinessRuleException("Korisničko ime mora imati najmanje 3 znaka.");
        if (fullName.Length < 3) throw new BusinessRuleException("Ime korisnika je obavezno.");

        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<User>(context);
        if (await repository.Query().AnyAsync(x => x.Username == username))
            throw new BusinessRuleException("Korisničko ime već postoji.");

        await repository.AddAsync(new User
        {
            Username = username,
            FullName = fullName,
            PasswordHash = passwordService.Hash(password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.Now
        });
        await repository.SaveChangesAsync();
    }

    public async Task DeactivateAsync(int id, int currentUserId, UserRole actorRole)
    {
        RolePermissions.EnsureCanManageUsers(actorRole);
        if (id == currentUserId)
            throw new BusinessRuleException("Ne možete deaktivirati nalog kojim ste trenutno prijavljeni.");

        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<User>(context);
        var user = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Korisnik nije pronađen.");
        user.IsActive = false;
        await repository.SaveChangesAsync();
    }

    public async Task ActivateAsync(int id, UserRole actorRole)
    {
        RolePermissions.EnsureCanManageUsers(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<User>(context);
        var user = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Korisnik nije pronađen.");
        user.IsActive = true;
        await repository.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(int id, string newPassword, UserRole actorRole)
    {
        RolePermissions.EnsureCanManageUsers(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<User>(context);
        var user = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Korisnik nije pronađen.");

        // Nova lozinka se čuva kao saltovani hash.
        user.PasswordHash = passwordService.Hash(newPassword);
        await repository.SaveChangesAsync();
    }
}
