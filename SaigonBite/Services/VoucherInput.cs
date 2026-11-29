namespace SaigonBite.Services;

/// <summary>What the Admin typed on the voucher form. Fields are nullable on purpose: the real rules live in the validator.</summary>
public class VoucherInput
{
    public string? Code { get; set; }
    public string? Type { get; set; }
    public decimal? Value { get; set; }
    public decimal? MaxDiscount { get; set; }
    public decimal? MinSubtotal { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}
