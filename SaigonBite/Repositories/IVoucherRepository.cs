using SaigonBite.Models.Entities;

namespace SaigonBite.Repositories;

public interface IVoucherRepository
{
    /// <summary>The voucher with this code (any state: the PricingEngine decides if it qualifies), or null.</summary>
    Task<Voucher?> GetByCodeAsync(string code);

    /// <summary>Vouchers for the Admin list, newest last valid day first. search = part of the code; status = "Active" or "Inactive" (the IsActive flag), or null for all.</summary>
    List<Voucher> Find(string? search, string? status);

    bool ExistsByCode(string code);

    /// <summary>Adds the voucher if it is new, otherwise saves the changes made to it.</summary>
    void Save(Voucher voucher);

    /// <summary>The voucher with this code, ready to be changed and saved, or null.</summary>
    Voucher? FindByCode(string code);
}
