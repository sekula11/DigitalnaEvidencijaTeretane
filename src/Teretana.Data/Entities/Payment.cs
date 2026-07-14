namespace Teretana.Data.Entities;

public sealed class Payment
{
    public int Id { get; set; }
    public int MembershipId { get; set; }
    public int CreatedByUserId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    public string ReceiptNumber { get; set; } = string.Empty;
    public Membership Membership { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
}
