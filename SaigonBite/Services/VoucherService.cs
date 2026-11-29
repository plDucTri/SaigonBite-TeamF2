using SaigonBite.Helpers;
using SaigonBite.Models.Entities;
using SaigonBite.Repositories;
using SaigonBite.Validators;

namespace SaigonBite.Services;

/// <summary>
/// Admin management of vouchers. Services never touch the database: they use IVoucherRepository.
/// Register as scoped.
/// </summary>
public class VoucherService : IVoucherService
{
    private const string NotFound = "Voucher not found.";

    private readonly IVoucherValidator _validator;
    private readonly IVoucherRepository _vouchers;
    private readonly TimeProvider _time;

    public VoucherService(IVoucherValidator validator, IVoucherRepository vouchers, TimeProvider time)
    {
        _validator = validator;
        _vouchers = vouchers;
        _time = time;
    }

    public IReadOnlyList<VoucherInfo> ListVouchers(string? search, string? status)
    {
        return _vouchers.Find(search, status).Select(ToInfo).ToList();
    }

    public ServiceResult<VoucherInfo> CreateVoucher(VoucherInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        VoucherInput clean = Clean(input, input.Code);

        IReadOnlyList<string> errors = _validator.Validate(clean, checkCode: true);
        if (errors.Count > 0)
            return ServiceResult<VoucherInfo>.Fail(errors);

        if (_vouchers.ExistsByCode(clean.Code!))
            return ServiceResult<VoucherInfo>.Fail("A voucher with this code already exists.");

        var voucher = new Voucher
        {
            Code = clean.Code!,
            Type = clean.Type!,
            Value = clean.Value!.Value,
            MaxDiscount = clean.MaxDiscount,
            MinSubtotal = clean.MinSubtotal ?? 0m,
            ValidFrom = clean.ValidFrom!.Value,
            ValidTo = clean.ValidTo!.Value,
            IsActive = true
        };
        _vouchers.Save(voucher);

        return ServiceResult<VoucherInfo>.Success(ToInfo(voucher));
    }

    public ServiceResult<VoucherInfo> GetVoucher(string code)
    {
        Voucher? voucher = _vouchers.FindByCode(NormalizeCode(code));
        if (voucher == null)
            return ServiceResult<VoucherInfo>.Fail(NotFound);

        return ServiceResult<VoucherInfo>.Success(ToInfo(voucher));
    }

    public ServiceResult<VoucherInfo> UpdateVoucher(string code, VoucherInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        Voucher? voucher = _vouchers.FindByCode(NormalizeCode(code));
        if (voucher == null)
            return ServiceResult<VoucherInfo>.Fail(NotFound);

        // The code never changes, so whatever is in input.Code is ignored.
        VoucherInput clean = Clean(input, voucher.Code);

        IReadOnlyList<string> errors = _validator.Validate(clean, checkCode: false);
        if (errors.Count > 0)
            return ServiceResult<VoucherInfo>.Fail(errors);

        voucher.Type = clean.Type!;
        voucher.Value = clean.Value!.Value;
        voucher.MaxDiscount = clean.MaxDiscount;
        voucher.MinSubtotal = clean.MinSubtotal ?? 0m;
        voucher.ValidFrom = clean.ValidFrom!.Value;
        voucher.ValidTo = clean.ValidTo!.Value;
        _vouchers.Save(voucher);

        return ServiceResult<VoucherInfo>.Success(ToInfo(voucher));
    }

    public ServiceResult<VoucherInfo> DeactivateVoucher(string code) => SetActive(code, false);

    public ServiceResult<VoucherInfo> ReactivateVoucher(string code) => SetActive(code, true);

    // Only the flag changes: a voucher is never deleted (BR9), so old orders keep their voucher code.
    private ServiceResult<VoucherInfo> SetActive(string code, bool active)
    {
        Voucher? voucher = _vouchers.FindByCode(NormalizeCode(code));
        if (voucher == null)
            return ServiceResult<VoucherInfo>.Fail(NotFound);

        voucher.IsActive = active;
        _vouchers.Save(voucher);

        return ServiceResult<VoucherInfo>.Success(ToInfo(voucher));
    }

    private static string NormalizeCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    // Tidies what the Admin typed before it is checked: capital code, capital type, and no maximum discount
    // for a fixed voucher (only a percentage voucher has one). An empty minimum subtotal means 0.
    private static VoucherInput Clean(VoucherInput input, string? code)
    {
        string type = (input.Type ?? string.Empty).Trim().ToUpperInvariant();
        return new VoucherInput
        {
            Code = NormalizeCode(code),
            Type = type,
            Value = input.Value,
            MaxDiscount = type == VoucherTypes.Percent ? input.MaxDiscount : null,
            MinSubtotal = input.MinSubtotal ?? 0m,
            ValidFrom = input.ValidFrom,
            ValidTo = input.ValidTo
        };
    }

    // What a customer would meet today (the same rules as PricingEngine.CheckVoucher).
    private VoucherInfo ToInfo(Voucher v)
    {
        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

        string state;
        if (!v.IsActive)
            state = VoucherStates.Inactive;
        else if (today < v.ValidFrom)
            state = VoucherStates.NotStarted;
        else if (today > v.ValidTo)
            state = VoucherStates.Expired;
        else
            state = VoucherStates.Active;

        return new VoucherInfo
        {
            Code = v.Code,
            Type = v.Type,
            Value = v.Value,
            MaxDiscount = v.MaxDiscount,
            MinSubtotal = v.MinSubtotal,
            ValidFrom = v.ValidFrom,
            ValidTo = v.ValidTo,
            IsActive = v.IsActive,
            State = state
        };
    }
}
