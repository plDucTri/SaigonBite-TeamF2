using SaigonBite.Services;

namespace SaigonBite.Validators;

public interface IVoucherValidator
{
    /// <summary>Returns the problems found (empty when the input is fine). checkCode = false for an edit, because the code never changes.</summary>
    IReadOnlyList<string> Validate(VoucherInput input, bool checkCode);
}
