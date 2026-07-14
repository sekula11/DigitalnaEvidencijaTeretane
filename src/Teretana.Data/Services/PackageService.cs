using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Repositories;

namespace Teretana.Data.Services;

public sealed class PackageService(IDbContextFactory<TeretanaDbContext> contextFactory)
{
    public async Task<IReadOnlyList<PackageRow>> GetAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<MembershipPackage>(context);
        return await repository.Query().OrderBy(x => x.DurationDays)
            .Select(x => new PackageRow(x.Id, x.Name, x.DurationDays, x.Price, x.IsActive))
            .ToListAsync();
    }

    public async Task<int> SaveAsync(int? id, string name, int durationDays, decimal price, UserRole actorRole)
    {
        RolePermissions.EnsureCanManagePackages(actorRole);
        name = name.Trim();
        if (name.Length < 2) throw new BusinessRuleException("Naziv paketa je obavezan.");
        if (durationDays <= 0) throw new BusinessRuleException("Trajanje mora biti veće od 0 dana.");
        if (price <= 0) throw new BusinessRuleException("Cijena mora biti veća od 0 KM.");

        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<MembershipPackage>(context);
        var currentId = id ?? 0;
        if (await repository.Query().AnyAsync(x => x.Id != currentId && x.Name.ToLower() == name.ToLower()))
            throw new BusinessRuleException("Paket sa ovim nazivom već postoji.");

        MembershipPackage package;
        if (id is null)
        {
            package = new MembershipPackage { IsActive = true };
            await repository.AddAsync(package);
        }
        else
        {
            package = await repository.GetByIdAsync(id.Value)
                ?? throw new BusinessRuleException("Paket nije pronađen.");
        }

        package.Name = name;
        package.DurationDays = durationDays;
        package.Price = price;
        await repository.SaveChangesAsync();
        return package.Id;
    }

    public async Task DeactivateAsync(int id, UserRole actorRole)
    {
        RolePermissions.EnsureCanManagePackages(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<MembershipPackage>(context);
        var package = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Paket nije pronađen.");
        package.IsActive = false;
        await repository.SaveChangesAsync();
    }

    public async Task ActivateAsync(int id, UserRole actorRole)
    {
        RolePermissions.EnsureCanManagePackages(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<MembershipPackage>(context);
        var package = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Paket nije pronađen.");
        package.IsActive = true;
        await repository.SaveChangesAsync();
    }
}
