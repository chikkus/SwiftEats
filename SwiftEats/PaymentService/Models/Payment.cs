using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models;

[Table("Payments")]
public class Payment
{
    [Column("id")] public long Id { get; set; }
    [Column("order_id")] public long OrderId { get; set; }
    [Column("amount")] public decimal Amount { get; set; }
    [Column("currency")] public string Currency { get; set; } = string.Empty;
    [Column("payment_method")] public string PaymentMethod { get; set; } = string.Empty;
    [Column("status")] public string Status { get; set; } = string.Empty; // PENDING|COMPLETED|FAILED
    [Column("external_ref")] public string? ExternalRef { get; set; }
    [Column("failure_code")] public string? FailureCode { get; set; }
    [Column("failure_message")] public string? FailureMessage { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime? UpdatedAt { get; set; }
}
