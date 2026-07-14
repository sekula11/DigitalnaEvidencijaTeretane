namespace Teretana.Data.Entities;

public sealed class Membership
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Member Member { get; set; } = null!;
    public MembershipPackage Package { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = [];
}
