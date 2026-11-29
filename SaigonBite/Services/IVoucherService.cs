namespace SaigonBite.Services;

public interface IVoucherService
{
    /// <summary>Vouchers for the Admin list. search = part of the code; status = Active or Inactive (the flag), or null for all.</summary>
    IReadOnlyList<VoucherInfo> ListVouchers(string? search, string? status);

    /// <summary>Adds a voucher (it starts active). The code is upper-cased and must be new.</summary>
    ServiceResult<VoucherInfo> CreateVoucher(VoucherInput input);

    ServiceResult<VoucherInfo> GetVoucher(string code);

    /// <summary>Changes a voucher. The code never changes; orders already placed keep their own amounts (BR17).</summary>
    ServiceResult<VoucherInfo> UpdateVoucher(string code, VoucherInput input);

    /// <summary>Soft delete: the row stays, so old orders keep their voucher code.</summary>
    ServiceResult<VoucherInfo> DeactivateVoucher(string code);

    ServiceResult<VoucherInfo> ReactivateVoucher(string code);
}
