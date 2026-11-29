using SaigonBite.Services;

namespace SaigonBite.ViewModels;

public class VoucherListViewModel
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public IReadOnlyList<VoucherInfo> Vouchers { get; set; } = Array.Empty<VoucherInfo>();
}
