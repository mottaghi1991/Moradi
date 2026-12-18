#nullable enable
using System;

namespace Domain.Payment;

public enum PaymentOrderType { Diet = 0, Shop = 1 }
public enum PaymentTransactionStatus { Pending = 0, Verified = 1, Failed = 2, Cancelled = 3 }

public sealed record PaymentGatewayOption(string Name, string DisplayName);

public sealed class PaymentTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public PaymentOrderType OrderType { get; set; }
    public int OrderId { get; set; }
    public string Gateway { get; set; } = "Zarinpal";
    public decimal Amount { get; set; }
    public string? GatewayToken { get; set; }
    public string? ReferenceId { get; set; }
    public PaymentTransactionStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAtUtc { get; set; }
}
