namespace Teretana.Data.Services;

public static class ReceiptNumberGenerator
{
    // Privremeni broj staje u kolonu od 40 znakova.
    public static string CreateTemporary() => $"TMP-{Guid.NewGuid():N}";

    public static string CreateFinal(DateTime paymentDate, int paymentId) =>
        $"RAC-{paymentDate:yyyyMMdd}-{paymentId:D6}";
}
