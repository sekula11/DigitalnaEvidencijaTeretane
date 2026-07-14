using Microsoft.EntityFrameworkCore;
using Teretana.Data.Entities;

namespace Teretana.Data;

public sealed class TeretanaDbContext(DbContextOptions<TeretanaDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MembershipPackage> MembershipPackages => Set<MembershipPackage>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Ograničenja u bazi sprečavaju upis neispravnih podataka.
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Korisnici");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Member>(entity =>
        {
            entity.ToTable("Clanovi");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FirstName).HasMaxLength(60).IsRequired();
            entity.Property(x => x.LastName).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(120);
            entity.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.Ignore(x => x.FullName);
        });

        modelBuilder.Entity<MembershipPackage>(entity =>
        {
            entity.ToTable("PaketiClanarine");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Price).HasPrecision(10, 2);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Paket_Trajanje", "[DurationDays] > 0");
                t.HasCheckConstraint("CK_Paket_Cijena", "[Price] > 0");
            });
        });

        modelBuilder.Entity<Membership>(entity =>
        {
            entity.ToTable("Clanarine", t =>
                t.HasCheckConstraint("CK_Clanarina_Datumi", "[EndDate] >= [StartDate]"));
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Member).WithMany(x => x.Memberships)
                .HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Package).WithMany(x => x.Memberships)
                .HasForeignKey(x => x.PackageId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Placanja", t =>
                t.HasCheckConstraint("CK_Placanje_Iznos", "[Amount] > 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(10, 2);
            entity.Property(x => x.ReceiptNumber).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.ReceiptNumber).IsUnique();
            entity.HasOne(x => x.Membership).WithMany(x => x.Payments)
                .HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedByUser).WithMany(x => x.Payments)
                .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
