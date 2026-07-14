using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Repositories;

namespace Teretana.Data.Services;

public sealed class MembershipService(IDbContextFactory<TeretanaDbContext> contextFactory)
{
    public async Task<(IReadOnlyList<SelectionItem> Members, IReadOnlyList<PackageRow> Packages)> GetOptionsAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var members = await context.Members.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new SelectionItem(x.Id, x.FirstName + " " + x.LastName)).ToListAsync();
        var packages = await context.MembershipPackages.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.DurationDays)
            .Select(x => new PackageRow(x.Id, x.Name, x.DurationDays, x.Price, x.IsActive)).ToListAsync();
        return (members, packages);
    }

    public async Task<IReadOnlyList<PaymentRow>> GetPaymentsAsync(string? search = null)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var query = context.Payments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(x => x.ReceiptNumber.Contains(value) ||
                x.Membership.Member.FirstName.Contains(value) ||
                x.Membership.Member.LastName.Contains(value));
        }

        return await query.OrderByDescending(x => x.PaymentDate)
            .Select(x => new PaymentRow(x.Id, x.ReceiptNumber,
                x.Membership.Member.FirstName + " " + x.Membership.Member.LastName,
                x.Membership.Package.Name, x.Membership.StartDate, x.Membership.EndDate,
                x.Amount, x.PaymentDate, x.CreatedByUser.FullName)).ToListAsync();
    }

    public async Task<ReceiptData> RegisterAsync(int memberId, int packageId, int userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var memberRepository = new EfRepository<Member>(context);
        var packageRepository = new EfRepository<MembershipPackage>(context);
        var membershipRepository = new EfRepository<Membership>(context);
        var paymentRepository = new EfRepository<Payment>(context);

        var member = await memberRepository.GetByIdAsync(memberId)
            ?? throw new BusinessRuleException("Član nije pronađen.");
        if (!member.IsActive) throw new BusinessRuleException("Neaktivnom članu se ne može dodijeliti članarina.");

        var package = await packageRepository.GetByIdAsync(packageId)
            ?? throw new BusinessRuleException("Paket nije pronađen.");
        if (!package.IsActive) throw new BusinessRuleException("Odabrani paket više nije aktivan.");

        var latestEnd = await context.Memberships.Where(x => x.MemberId == memberId)
            .Select(x => (DateOnly?)x.EndDate).MaxAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var period = MembershipPeriodCalculator.Calculate(latestEnd, today, package.DurationDays);

        var membership = new Membership
        {
            MemberId = memberId,
            PackageId = packageId,
            StartDate = period.Start,
            EndDate = period.End,
            CreatedAt = DateTime.Now
        };
        await membershipRepository.AddAsync(membership);

        var payment = new Payment
        {
            Membership = membership,
            CreatedByUserId = userId,
            Amount = package.Price,
            PaymentDate = DateTime.Now,
            ReceiptNumber = ReceiptNumberGenerator.CreateTemporary()
        };
        await paymentRepository.AddAsync(payment);
        await paymentRepository.SaveChangesAsync();

        // Konačni broj računa sadrži ID sačuvane uplate.
        payment.ReceiptNumber = ReceiptNumberGenerator.CreateFinal(payment.PaymentDate, payment.Id);
        await paymentRepository.SaveChangesAsync();
        await transaction.CommitAsync();

        var issuedBy = await context.Users.AsNoTracking()
            .Where(x => x.Id == userId).Select(x => x.FullName).SingleAsync();
        return new ReceiptData(payment.ReceiptNumber, member.FullName, package.Name,
            period.Start, period.End, payment.Amount, payment.PaymentDate, issuedBy);
    }

    public async Task<ReceiptData> GetReceiptAsync(int paymentId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        return await context.Payments.AsNoTracking().Where(x => x.Id == paymentId)
            .Select(x => new ReceiptData(x.ReceiptNumber,
                x.Membership.Member.FirstName + " " + x.Membership.Member.LastName,
                x.Membership.Package.Name, x.Membership.StartDate, x.Membership.EndDate,
                x.Amount, x.PaymentDate, x.CreatedByUser.FullName))
            .SingleOrDefaultAsync() ?? throw new BusinessRuleException("Uplata nije pronađena.");
    }

    public async Task<string> CancelAsync(int paymentId, UserRole actorRole)
    {
        RolePermissions.EnsureCanCancelMembership(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();

        var payment = await context.Payments
            .Include(x => x.Membership)
            .SingleOrDefaultAsync(x => x.Id == paymentId)
            ?? throw new BusinessRuleException("Uplata nije pronađena ili je već poništena.");

        var paymentCount = await context.Payments.CountAsync(x => x.MembershipId == payment.MembershipId);
        if (paymentCount != 1)
            throw new BusinessRuleException("Članarina sa više uplata ne može se automatski poništiti.");

        var receiptNumber = payment.ReceiptNumber;
        // Transakcija briše uplatu i članarinu zajedno.
        context.Payments.Remove(payment);
        context.Memberships.Remove(payment.Membership);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return receiptNumber;
    }
}
