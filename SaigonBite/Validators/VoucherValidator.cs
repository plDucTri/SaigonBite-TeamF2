using System.Text.RegularExpressions;
using SaigonBite.Helpers;
using SaigonBite.Services;

namespace SaigonBite.Validators;

/// <summary>The rules for a voucher (BR9) and the same limits as the CHECK constraints of the Vouchers table.</summary>
public class VoucherValidator : IVoucherValidator
{
    /// <summary>The column is DECIMAL(12,2), so this only stops typing mistakes.</summary>
    public const decimal MaxAmount = 1_000_000_000m;

    // The service upper-cases the code before it asks for the check. \z instead of $ (no trailing newline).
    private static readonly Regex CodePattern =
        new(@"^[A-Z0-9-]{3,30}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public IReadOnlyList<string> Validate(VoucherInput input, bool checkCode)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new List<string>();

        if (checkCode && !CodePattern.IsMatch(input.Code ?? string.Empty))
            errors.Add("Voucher code must have 3 to 30 letters, digits or hyphens.");

        bool percent = input.Type == VoucherTypes.Percent;
        bool fixedAmount = input.Type == VoucherTypes.Fixed;
        if (!percent && !fixedAmount)
            errors.Add("Type must be Percentage or Fixed amount.");

        // The value is a percent or an amount of VND, depending on the type.
        if (input.Value is null || input.Value <= 0)
            errors.Add("Value must be more than 0.");
        else if (percent && input.Value > 100)
            errors.Add("A percentage cannot be more than 100.");
        else if (fixedAmount && input.Value != Math.Floor(input.Value.Value))
            errors.Add("A fixed amount must be a whole number of VND.");

        // A comparison with an empty (null) value is simply false, so an empty maximum or minimum is fine.
        if (input.MaxDiscount <= 0)
            errors.Add("Maximum discount must be more than 0, or left empty.");

        if (input.MinSubtotal < 0)
            errors.Add("Minimum subtotal cannot be negative.");

        if (input.Value > MaxAmount || input.MaxDiscount > MaxAmount || input.MinSubtotal > MaxAmount)
            errors.Add("Amounts cannot be more than 1,000,000,000 VND.");

        if (input.ValidFrom is null || input.ValidTo is null)
            errors.Add("Enter the first and the last valid day.");
        else if (input.ValidTo < input.ValidFrom)
            errors.Add("The last valid day must not be before the first valid day.");

        return errors;
    }
}
