using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Teretana.Data;

// EF alat koristi ovu klasu kada iz terminala pravimo ili primjenjujemo migracije.
public sealed class TeretanaDbContextFactory : IDesignTimeDbContextFactory<TeretanaDbContext>
{
    public TeretanaDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            "Server=localhost\\SQLEXPRESS;Database=TeretanaDb;Trusted_Connection=True;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<TeretanaDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new TeretanaDbContext(options);
    }
}
