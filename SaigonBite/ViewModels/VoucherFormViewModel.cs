using System.ComponentModel.DataAnnotations;
using SaigonBite.Helpers;

namespace SaigonBite.ViewModels;

/// <summary>
/// The voucher form. Amounts are whole numbers on purpose (whole VND, whole percent), so the language
/// of the page can never change how a number is read. The real rules live in the validator.
/// </summary>
public class VoucherFormViewModel
{
    [StringLength(30, ErrorMessage = "Text is too long.")]
    public string? Code { get; set; }

    public string? Type { get; set; } = VoucherTypes.Percent;

    public int? Value { get; set; }

    public int? MaxDiscount { get; set; }

    public int? MinSubtotal { get; set; } = 0;

    public DateOnly? ValidFrom { get; set; }

    public DateOnly? ValidTo { get; set; }

    // Set by the controller for the Edit page (the code is then shown but cannot be changed), never posted.
    public bool IsEdit { get; set; }
}
