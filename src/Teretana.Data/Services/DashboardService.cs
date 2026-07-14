using Microsoft.EntityFrameworkCore;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;

namespace Teretana.Data.Services;

public sealed class DashboardService(IDbContextFactory<TeretanaDbContext> contextFactory)
{
    public async Task<DashboardData> GetAsync(UserRole actorRole)
    {
        RolePermissions.EnsureCanViewDashboard(actorRole);
        await using var context = await contextFactory.CreateDbContextAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var inSevenDays = today.AddDays(7);

        var lastEnds = context.Members.Where(x => x.IsActive)
            .Select(x => new { x.Id, LastEnd = x.Memberships.Select(m => (DateOnly?)m.EndDate).Max() });
        var active = await lastEnds.CountAsync(x => x.LastEnd >= today);
        var expired = await lastEnds.CountAsync(x => x.LastEnd != null && x.LastEnd < today);
        var soon = await lastEnds.CountAsync(x => x.LastEnd >= today && x.LastEnd <= inSevenDays);

        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var monthlyRevenue = await context.Payments.Where(x => x.PaymentDate >= monthStart)
            .SumAsync(x => (decimal?)x.Amount) ?? 0;

        var sixMonthsAgo = monthStart.AddMonths(-5);
        var rawRevenue = await context.Payments.AsNoTracking()
            .Where(x => x.PaymentDate >= sixMonthsAgo)
            .GroupBy(x => new { x.PaymentDate.Year, x.PaymentDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Amount = g.Sum(x => x.Amount) })
            .ToListAsync();
        var points = Enumerable.Range(0, 6).Select(i => sixMonthsAgo.AddMonths(i))
            .Select(month => new RevenuePoint(month.ToString("MM/yyyy"),
                rawRevenue.FirstOrDefault(x => x.Year == month.Year && x.Month == month.Month)?.Amount ?? 0))
            .ToList();

        return new DashboardData(active, expired, soon, monthlyRevenue, points);
    }
}
