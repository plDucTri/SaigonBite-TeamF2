using Microsoft.EntityFrameworkCore;
using SaigonBite.Helpers;
using SaigonBite.Models.Entities;

namespace SaigonBite.Repositories;

public class VoucherRepository : IVoucherRepository
{
    private readonly SaigonBiteContext _db;

    public VoucherRepository(SaigonBiteContext db)
    {
        _db = db;
    }

    public Task<Voucher?> GetByCodeAsync(string code) =>
        _db.Vouchers.FirstOrDefaultAsync(v => v.Code == code);

    public List<Voucher> Find(string? search, string? status)
    {
        IQueryable<Voucher> query = _db.Vouchers.AsNoTracking();

        // SQL Server ignores letter case here.
        string text = (search ?? string.Empty).Trim();
        if (text.Length > 0)
            query = query.Where(v => v.Code.Contains(text));

        if (status == AccountStatus.Active)
            query = query.Where(v => v.IsActive);
        else if (status == AccountStatus.Inactive)
            query = query.Where(v => !v.IsActive);

        return query.OrderByDescending(v => v.ValidTo).ThenBy(v => v.Code).ToList();
    }

    public bool ExistsByCode(string code) => _db.Vouchers.Any(v => v.Code == code);

    public void Save(Voucher voucher)
    {
        // A voucher that was not read from the database is new.
        if (_db.Entry(voucher).State == EntityState.Detached)
            _db.Vouchers.Add(voucher);

        _db.SaveChanges();
    }

    public Voucher? FindByCode(string code) => _db.Vouchers.FirstOrDefault(v => v.Code == code);
}
