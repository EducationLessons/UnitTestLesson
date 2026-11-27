namespace M04.TestDoubles;

/// <summary>Sipariş satırı.</summary>
public sealed record OrderLine(string ProductCode, int Quantity, decimal UnitPrice);

/// <summary>Sipariş sonucunu anlatan sonuç nesnesi (istisna yerine "result" deseni).</summary>
public sealed record OrderResult(bool IsSuccessful, string? OrderNumber, string? FailureReason)
{
    public static OrderResult Success(string orderNumber) => new(true, orderNumber, null);
    public static OrderResult Failure(string reason) => new(false, null, reason);
}
