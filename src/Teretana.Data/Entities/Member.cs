namespace Teretana.Data.Entities;

public sealed class Member
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateTime RegistrationDate { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;
    public ICollection<Membership> Memberships { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}";
}
