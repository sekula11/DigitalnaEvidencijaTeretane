using Microsoft.EntityFrameworkCore;
using Teretana.Data.Entities;

namespace Teretana.Data.Services;

public sealed class DatabaseInitializer(
    IDbContextFactory<TeretanaDbContext> contextFactory,
    PasswordService passwordService)
{
    public async Task InitializeAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await context.Database.MigrateAsync();

        // Početni korisnici i paketi dodaju se samo jednom.
        if (!await context.Users.AnyAsync())
        {
            context.Users.AddRange(
                new User
                {
                    Username = "admin",
                    FullName = "Glavni administrator",
                    PasswordHash = passwordService.Hash("Admin123!"),
                    Role = UserRole.Administrator,
                    IsActive = true
                },
                new User
                {
                    Username = "recepcija",
                    FullName = "Radnik recepcije",
                    PasswordHash = passwordService.Hash("Recepcija123!"),
                    Role = UserRole.Recepcija,
                    IsActive = true
                });
        }

        if (!await context.MembershipPackages.AnyAsync())
        {
            context.MembershipPackages.AddRange(
                new MembershipPackage { Name = "Dnevna", DurationDays = 1, Price = 5m },
                new MembershipPackage { Name = "Mjesečna", DurationDays = 30, Price = 40m },
                new MembershipPackage { Name = "Godišnja", DurationDays = 365, Price = 350m });
        }

        await context.SaveChangesAsync();

        // Demo članovi se prepoznaju po e-mailu i dodaju samo jednom.
        var adminId = await context.Users.Where(x => x.Username == "admin").Select(x => x.Id).SingleAsync();
        var monthly = await context.MembershipPackages.OrderBy(x => x.Id)
            .FirstAsync(x => x.DurationDays == 30);
        var yearly = await context.MembershipPackages.OrderBy(x => x.Id)
            .FirstAsync(x => x.DurationDays == 365);
        var daily = await context.MembershipPackages.OrderBy(x => x.Id)
            .FirstAsync(x => x.DurationDays == 1);
        var shortPackage = await context.MembershipPackages.OrderBy(x => x.Id)
            .FirstOrDefaultAsync(x => x.DurationDays == 15) ?? monthly;
        var today = DateOnly.FromDateTime(DateTime.Today);

        await AddDemoMemberAsync(context, adminId, monthly,
            "Ana", "Kovač", "+387 61 111 222", "ana.kovac@demo.ba",
            true, today.AddDays(-10), today.AddDays(19), "DEMO-ANA-001");

        await AddDemoMemberAsync(context, adminId, monthly,
            "Marko", "Marković", "+387 61 222 333", "marko.markovic@demo.ba",
            true, today.AddDays(-45), today.AddDays(-16), "DEMO-MARKO-001");

        await AddDemoMemberAsync(context, adminId, yearly,
            "Ivana", "Petrović", "+387 61 333 444", "ivana.petrovic@demo.ba",
            true, today.AddDays(-164), today.AddDays(200), "DEMO-IVANA-001");

        await AddDemoMemberAsync(context, adminId, monthly,
            "Jelena", "Jurić", "+387 61 444 555", "jelena.juric@demo.ba",
            true, today.AddDays(-24), today.AddDays(5), "DEMO-JELENA-001");

        // Istekle članarine daju podatke za prethodne mjesece.
        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Adnan", "Dedić", "+387 61 600 101", "adnan.dedic@demo.ba",
            true, today.AddMonths(-3), "DEMO-ADNAN-001");

        await AddDemoMemberEndingOnAsync(context, adminId, shortPackage,
            "Lejla", "Mušić", "+387 61 600 102", "lejla.music@demo.ba",
            true, today.AddMonths(-4), "DEMO-LEJLA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Nikola", "Simić", "+387 61 600 103", "nikola.simic@demo.ba",
            true, today.AddMonths(-5), "DEMO-NIKOLA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, yearly,
            "Sara", "Bašić", "+387 61 600 104", "sara.basic@demo.ba",
            true, today.AddMonths(-3).AddDays(-8), "DEMO-SARA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, daily,
            "Amar", "Alić", "+387 61 600 105", "amar.alic@demo.ba",
            true, today.AddDays(-1), "DEMO-AMAR-001");

        // Važeće članarine imaju različite datume isteka.
        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Milica", "Ilić", "+387 61 600 106", "milica.ilic@demo.ba",
            true, today.AddDays(10), "DEMO-MILICA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Haris", "Softić", "+387 61 600 107", "haris.softic@demo.ba",
            true, today.AddDays(25), "DEMO-HARIS-001");

        await AddDemoMemberEndingOnAsync(context, adminId, yearly,
            "Emina", "Selimović", "+387 61 600 108", "emina.selimovic@demo.ba",
            true, today.AddDays(90), "DEMO-EMINA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, yearly,
            "Stefan", "Nikolić", "+387 61 600 109", "stefan.nikolic@demo.ba",
            true, today.AddDays(300), "DEMO-STEFAN-001");

        await AddDemoMemberEndingOnAsync(context, adminId, shortPackage,
            "Aida", "Rizvić", "+387 61 600 110", "aida.rizvic@demo.ba",
            true, today, "DEMO-AIDA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Dino", "Kadribegović", "+387 61 600 111", "dino.kadribegovic@demo.ba",
            true, today.AddDays(7), "DEMO-DINO-001");

        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Maja", "Jovanović", "+387 61 600 112", "maja.jovanovic@demo.ba",
            true, today.AddDays(-1), "DEMO-MAJA-001");

        await AddDemoMemberEndingOnAsync(context, adminId, daily,
            "Tarik", "Begović", "+387 61 600 113", "tarik.begovic@demo.ba",
            true, today, "DEMO-TARIK-001");

        await AddDemoMemberEndingOnAsync(context, adminId, monthly,
            "Lamija", "Osmanović", "+387 61 600 114", "lamija.osmanovic@demo.ba",
            false, today.AddMonths(-4).AddDays(-12), "DEMO-LAMIJA-001");

        if (!await context.Members.AnyAsync(x => x.Email == "emir.hadzic@demo.ba"))
        {
            context.Members.Add(new Member
            {
                FirstName = "Emir",
                LastName = "Hadžić",
                Phone = "+387 61 555 666",
                Email = "emir.hadzic@demo.ba",
                RegistrationDate = DateTime.Now.AddMonths(-2),
                IsActive = false
            });
        }

        if (!await context.Members.AnyAsync(x => x.Email == "petar.pavlovic@demo.ba"))
        {
            context.Members.Add(new Member
            {
                FirstName = "Petar",
                LastName = "Pavlović",
                Phone = "+387 61 600 115",
                Email = "petar.pavlovic@demo.ba",
                RegistrationDate = DateTime.Now.AddMonths(-1),
                IsActive = true
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task AddDemoMemberAsync(TeretanaDbContext context, int adminId,
        MembershipPackage package, string firstName, string lastName, string phone,
        string email, bool isActive, DateOnly startDate, DateOnly endDate, string receiptNumber)
    {
        if (await context.Members.AnyAsync(x => x.Email == email)) return;

        var membership = new Membership
        {
            PackageId = package.Id,
            StartDate = startDate,
            EndDate = endDate,
            CreatedAt = startDate.ToDateTime(new TimeOnly(9, 0))
        };
        membership.Payments.Add(new Payment
        {
            CreatedByUserId = adminId,
            Amount = package.Price,
            PaymentDate = startDate.ToDateTime(new TimeOnly(9, 0)),
            ReceiptNumber = receiptNumber
        });

        var member = new Member
        {
            FirstName = firstName,
            LastName = lastName,
            Phone = phone,
            Email = email,
            RegistrationDate = startDate.ToDateTime(TimeOnly.MinValue),
            IsActive = isActive
        };
        member.Memberships.Add(membership);
        context.Members.Add(member);
    }

    private static Task AddDemoMemberEndingOnAsync(TeretanaDbContext context, int adminId,
        MembershipPackage package, string firstName, string lastName, string phone,
        string email, bool isActive, DateOnly endDate, string receiptNumber)
    {
        var startDate = endDate.AddDays(-(package.DurationDays - 1));
        return AddDemoMemberAsync(context, adminId, package, firstName, lastName,
            phone, email, isActive, startDate, endDate, receiptNumber);
    }
}
