using Teretana.Data.Entities;

namespace Teretana.Data.Dtos;

public sealed record UserSession(int Id, string FullName, UserRole Role);
public sealed record MemberRow(int Id, string FirstName, string LastName, string? Phone,
    string? Email, DateOnly? DateOfBirth, bool IsActive,
    DateOnly? MembershipEnd, string MembershipStatus)
{
    public string FullName => $"{FirstName} {LastName}";
}
public sealed record PackageRow(int Id, string Name, int DurationDays, decimal Price, bool IsActive);
public sealed record SelectionItem(int Id, string DisplayName);
public sealed record PaymentRow(int Id, string ReceiptNumber, string MemberName, string PackageName,
    DateOnly StartDate, DateOnly EndDate, decimal Amount, DateTime PaymentDate, string CreatedBy);
public sealed record ReceiptData(string ReceiptNumber, string MemberName, string PackageName,
    DateOnly StartDate, DateOnly EndDate, decimal Amount, DateTime PaymentDate, string IssuedBy);
public sealed record DashboardData(int ActiveMembers, int ExpiredMemberships,
    int ExpiringSoon, decimal MonthlyRevenue, IReadOnlyList<RevenuePoint> RevenueByMonth);
public sealed record RevenuePoint(string Month, decimal Amount);
public sealed record UserRow(int Id, string Username, string FullName, UserRole Role, bool IsActive);
