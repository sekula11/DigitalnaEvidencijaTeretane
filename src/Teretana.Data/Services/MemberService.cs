using System.Text.RegularExpressions;
using Gridify;
using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Repositories;

namespace Teretana.Data.Services;

public sealed class MemberService(IDbContextFactory<TeretanaDbContext> contextFactory)
{
    public async Task<IReadOnlyList<MemberRow>> GetAsync(string? search = null, bool includeInactive = false)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<Member>(context);
        IQueryable<Member> query = repository.Query();

        if (!includeInactive)
            query = query.Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Gridify pretvara bezbjedan tekst pretrage u LINQ/SQL filter.
            var safeSearch = Regex.Replace(search.Trim(), @"[^\p{L}\p{N}@._+\- ]", "");
            if (safeSearch.Length > 0)
                query = query.ApplyFiltering(
                    $"FirstName=*{safeSearch}|LastName=*{safeSearch}|Email=*{safeSearch}|Phone=*{safeSearch}");
        }

        var data = await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new
            {
                x.Id,
                x.FirstName,
                x.LastName,
                x.Phone,
                x.Email,
                x.DateOfBirth,
                x.IsActive,
                MembershipEnd = x.Memberships.Select(m => (DateOnly?)m.EndDate).Max()
            })
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        return data.Select(x => new MemberRow(x.Id, x.FirstName, x.LastName, x.Phone,
            x.Email, x.DateOfBirth, x.IsActive, x.MembershipEnd,
            GetStatus(x.MembershipEnd, today))).ToList();
    }

    public async Task<int> SaveAsync(int? id, string firstName, string lastName,
        string? phone, string? email, DateOnly? dateOfBirth)
    {
        firstName = firstName.Trim();
        lastName = lastName.Trim();
        phone = NormalizeOptional(phone);
        email = NormalizeOptional(email)?.ToLowerInvariant();

        if (firstName.Length < 2 || lastName.Length < 2)
            throw new BusinessRuleException("Ime i prezime moraju imati najmanje 2 znaka.");
        if (phone is null && email is null)
            throw new BusinessRuleException("Unesite telefon ili e-mail člana.");
        if (email is not null && !System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new BusinessRuleException("E-mail adresa nije ispravna.");
        if (dateOfBirth > DateOnly.FromDateTime(DateTime.Today))
            throw new BusinessRuleException("Datum rođenja ne može biti u budućnosti.");

        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<Member>(context);
        var currentId = id ?? 0;

        if (email is not null && await repository.Query().AnyAsync(x =>
                x.Id != currentId && x.Email != null && x.Email.ToLower() == email))
            throw new BusinessRuleException("Član sa ovim e-mailom već postoji.");

        if (phone is not null && await repository.Query().AnyAsync(x =>
                x.Id != currentId && x.Phone == phone &&
                x.FirstName.ToLower() == firstName.ToLower() &&
                x.LastName.ToLower() == lastName.ToLower()))
            throw new BusinessRuleException("Član sa istim imenom, prezimenom i telefonom već postoji.");

        Member member;
        if (id is null)
        {
            member = new Member { RegistrationDate = DateTime.Now, IsActive = true };
            await repository.AddAsync(member);
        }
        else
        {
            member = await repository.GetByIdAsync(id.Value)
                ?? throw new BusinessRuleException("Član nije pronađen.");
        }

        member.FirstName = firstName;
        member.LastName = lastName;
        member.Phone = phone;
        member.Email = email;
        member.DateOfBirth = dateOfBirth;
        await repository.SaveChangesAsync();
        return member.Id;
    }

    public async Task DeactivateAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<Member>(context);
        var member = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Član nije pronađen.");
        member.IsActive = false;
        await repository.SaveChangesAsync();
    }

    public async Task ActivateAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var repository = new EfRepository<Member>(context);
        var member = await repository.GetByIdAsync(id)
            ?? throw new BusinessRuleException("Član nije pronađen.");
        member.IsActive = true;
        await repository.SaveChangesAsync();
    }

    private static string GetStatus(DateOnly? endDate, DateOnly today) => endDate switch
    {
        null => "Nema članarinu",
        _ when endDate < today => "Istekla",
        _ when endDate <= today.AddDays(7) => "Ističe uskoro",
        _ => "Aktivna"
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
