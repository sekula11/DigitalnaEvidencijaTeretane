namespace Teretana.Data.Services;

public static class MembershipPeriodCalculator
{
    public static (DateOnly Start, DateOnly End) Calculate(
        DateOnly? latestEndDate, DateOnly today, int durationDays)
    {
        if (durationDays <= 0)
            throw new BusinessRuleException("Trajanje paketa mora biti veće od 0 dana.");

        // Produženje čuva preostale dane postojeće članarine.
        var start = latestEndDate >= today ? latestEndDate.Value.AddDays(1) : today;
        return (start, start.AddDays(durationDays - 1));
    }
}
