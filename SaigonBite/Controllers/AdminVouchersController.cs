using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Helpers;
using SaigonBite.Services;
using SaigonBite.ViewModels;

namespace SaigonBite.Controllers;

/// <summary>
/// Admin Portal: Vouchers. Only the Admin role may open it (NFR4).
/// A voucher is never deleted: Deactivate only switches it off, so old orders keep their voucher code.
/// </summary>
[Authorize(Roles = Roles.Admin)]
[Route("Admin/Vouchers")]
public class AdminVouchersController : Controller
{
    private readonly IVoucherService _vouchers;
    private readonly TimeProvider _time;

    public AdminVouchersController(IVoucherService vouchers, TimeProvider time)
    {
        _vouchers = vouchers;
        _time = time;
    }

    [HttpGet("")]
    public IActionResult OpenVoucherList(string? search, string? status)
    {
        var vm = new VoucherListViewModel
        {
            Search = search,
            Status = status,
            Vouchers = _vouchers.ListVouchers(search, status)
        };

        return View(vm);
    }

    [HttpGet("New")]
    public IActionResult Create()
    {
        // Start with a percentage voucher that is valid from today.
        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        return View(new VoucherFormViewModel { ValidFrom = today });
    }

    [HttpPost("New"), ValidateAntiForgeryToken]
    public IActionResult CreateVoucher(VoucherFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var result = _vouchers.CreateVoucher(ToInput(vm));
            if (result.Ok)
            {
                TempData["Notice"] = "Voucher created.";
                return RedirectToAction(nameof(OpenVoucherList));
            }

            AddErrors(result.Errors);
        }

        // Something was wrong: show the form again with what the admin typed.
        return View("Create", vm);
    }

    [HttpGet("{code}/Edit")]
    public IActionResult Edit(string code)
    {
        var result = _vouchers.GetVoucher(code);
        if (!result.Ok)
            return VoucherMissing();

        return View(ToForm(result.Value!));
    }

    [HttpPost("{code}/Edit"), ValidateAntiForgeryToken]
    public IActionResult UpdateVoucher(string code, VoucherFormViewModel vm)
    {
        if (!_vouchers.GetVoucher(code).Ok)
            return VoucherMissing();

        if (ModelState.IsValid)
        {
            var result = _vouchers.UpdateVoucher(code, ToInput(vm));
            if (result.Ok)
            {
                TempData["Notice"] = "Voucher saved.";
                return RedirectToAction(nameof(OpenVoucherList));
            }

            AddErrors(result.Errors);
        }

        // Something was wrong: show the form again with what the admin typed. The code is not posted, so put it back.
        vm.Code = code;
        vm.IsEdit = true;
        return View("Edit", vm);
    }

    // Soft delete: the voucher stays in the database with IsActive = false.
    [HttpPost("{code}/Deactivate"), ValidateAntiForgeryToken]
    public IActionResult DeactivateVoucher(string code, string? returnUrl)
    {
        var result = _vouchers.DeactivateVoucher(code);

        if (result.Ok)
            TempData["Notice"] = "Voucher deactivated.";
        else
            TempData["Error"] = result.Errors[0];

        return BackTo(returnUrl);
    }

    [HttpPost("{code}/Reactivate"), ValidateAntiForgeryToken]
    public IActionResult ReactivateVoucher(string code, string? returnUrl)
    {
        var result = _vouchers.ReactivateVoucher(code);

        if (result.Ok)
            TempData["Notice"] = "Voucher reactivated.";
        else
            TempData["Error"] = result.Errors[0];

        return BackTo(returnUrl);
    }

    // ---------- helpers ----------

    // Whole numbers from the form become the decimals the service works with.
    private static VoucherInput ToInput(VoucherFormViewModel vm) => new()
    {
        Code = vm.Code,
        Type = vm.Type,
        Value = vm.Value,
        MaxDiscount = vm.MaxDiscount,
        MinSubtotal = vm.MinSubtotal,
        ValidFrom = vm.ValidFrom,
        ValidTo = vm.ValidTo
    };

    private void AddErrors(IEnumerable<string> errors)
    {
        foreach (string error in errors)
            ModelState.AddModelError(string.Empty, error);
    }

    private static VoucherFormViewModel ToForm(VoucherInfo v) => new()
    {
        Code = v.Code,
        Type = v.Type,
        Value = (int)v.Value,
        MaxDiscount = (int?)v.MaxDiscount,
        MinSubtotal = (int)v.MinSubtotal,
        ValidFrom = v.ValidFrom,
        ValidTo = v.ValidTo,
        IsEdit = true
    };

    // A link to a voucher that no longer exists: go back to the list with a message.
    private IActionResult VoucherMissing()
    {
        TempData["Error"] = "Voucher not found.";
        return RedirectToAction(nameof(OpenVoucherList));
    }

    // Go back to the page the admin came from (only a page on this site), else to the list.
    private IActionResult BackTo(string? returnUrl)
    {
        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl!);

        return RedirectToAction(nameof(OpenVoucherList));
    }
}
