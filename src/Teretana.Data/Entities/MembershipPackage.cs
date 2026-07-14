namespace Teretana.Data.Entities;

public sealed class MembershipPackage
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Membership> Memberships { get; set; } = [];
}
