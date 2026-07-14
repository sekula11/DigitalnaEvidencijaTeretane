using Teretana.Data.Entities;

namespace Teretana.Data.Services;

// Provjerava dozvole i izvan korisničkog interfejsa.
public static class RolePermissions
{
    public static void EnsureCanManagePackages(UserRole role)
    {
        if (role != UserRole.Administrator)
            throw new BusinessRuleException("Samo administrator može upravljati paketima članarine.");
    }

    public static void EnsureCanManageUsers(UserRole role)
    {
        if (role != UserRole.Administrator)
            throw new BusinessRuleException("Samo administrator može upravljati korisničkim nalozima.");
    }

    public static void EnsureCanViewDashboard(UserRole role)
    {
        if (role != UserRole.Administrator)
            throw new BusinessRuleException("Finansijski pregled je dostupan samo administratoru.");
    }

    public static void EnsureCanCancelMembership(UserRole role)
    {
        if (role is not (UserRole.Administrator or UserRole.Recepcija))
            throw new BusinessRuleException("Nemate pravo poništiti članarinu.");
    }
}
