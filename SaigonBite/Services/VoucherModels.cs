namespace SaigonBite.Services;

/// <summary>What the Admin list shows for a voucher: today, would a customer be able to use it?</summary>
public static class VoucherStates
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";       // the Admin switched it off
    public const string Expired = "Expired";         // the last valid day has passed
    public const string NotStarted = "Not started";  // the first valid day has not come yet
}

/// <summary>A voucher as the Admin pages see it.</summary>
public class VoucherInfo
{
    public string Code { get; set; } = "";
    public string Type { get; set; } = "";          // PERCENT or FIXED
    public decimal Value { get; set; }              // a percent, or VND for FIXED
    public decimal? MaxDiscount { get; set; }       // PERCENT only
    public decimal MinSubtotal { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public bool IsActive { get; set; }

    /// <summary>One of VoucherStates.</summary>
    public string State { get; set; } = "";
}
