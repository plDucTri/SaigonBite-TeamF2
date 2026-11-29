using Microsoft.EntityFrameworkCore;
using SaigonBite.Helpers;
using SaigonBite.Models.Entities;
using SaigonBite.Repositories;
using SaigonBite.Services;
using SaigonBite.Validators;

namespace SaigonBite.Tests.Services;

/// <summary>
/// Admin voucher management on an EF InMemory database: real validator, real repository, real service.
/// The FakeClock says it is 25 November 2026, so V10 (20 to 30 November) is valid "today".
/// </summary>
public class VoucherServiceTests
{
    private static VoucherService NewService(RegistrationTestSetup setup) =>
        new(new VoucherValidator(), new VoucherRepository(setup.Db), setup.Clock);

    // V10 of the workbook: 10%, cap 30,000, minimum subtotal 100,000, 20 to 30 November.
    private static VoucherInput V10() => new()
    {
        Code = "V10",
        Type = "PERCENT",
        Value = 10,
        MaxDiscount = 30000,
        MinSubtotal = 100000,
        ValidFrom = new DateOnly(2026, 11, 20),
        ValidTo = new DateOnly(2026, 11, 30)
    };

    // The voucher row as it is in the database now.
    private static Voucher Stored(RegistrationTestSetup setup, string code) =>
        setup.Db.Vouchers.AsNoTracking().Single(v => v.Code == code);

    // ---------- add ----------

    [Fact]
    public void Add_saves_an_active_voucher_with_a_capital_code()
    {
        using var setup = new RegistrationTestSetup();
        VoucherInput input = V10();
        input.Code = " v10 ";

        var result = NewService(setup).CreateVoucher(input);

        Assert.True(result.Ok);
        Voucher saved = Stored(setup, "V10");
        Assert.True(saved.IsActive);
        Assert.Equal("PERCENT", saved.Type);
        Assert.Equal(10m, saved.Value);
        Assert.Equal(30000m, saved.MaxDiscount);
        Assert.Equal(100000m, saved.MinSubtotal);
        Assert.Equal(new DateOnly(2026, 11, 20), saved.ValidFrom);
        Assert.Equal(new DateOnly(2026, 11, 30), saved.ValidTo);
    }

    [Fact]
    public void Add_refuses_a_code_that_already_exists_in_any_letter_case()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        Assert.True(service.CreateVoucher(V10()).Ok);

        VoucherInput again = V10();
        again.Code = "v10";
        var result = service.CreateVoucher(again);

        Assert.False(result.Ok);
        Assert.Contains("A voucher with this code already exists.", result.Errors);
        Assert.Equal(1, setup.Db.Vouchers.Count());
    }

    [Fact]
    public void Add_with_a_bad_value_saves_nothing()
    {
        using var setup = new RegistrationTestSetup();
        VoucherInput input = V10();
        input.Value = 0;

        var result = NewService(setup).CreateVoucher(input);

        Assert.False(result.Ok);
        Assert.Empty(setup.Db.Vouchers);
    }

    [Fact]
    public void A_fixed_voucher_never_keeps_a_maximum_discount()
    {
        using var setup = new RegistrationTestSetup();
        VoucherInput input = V10();
        input.Code = "FIX50";
        input.Type = "fixed";          // any letter case is accepted
        input.Value = 50000;
        input.MaxDiscount = 5000;      // typed by mistake: only a percentage voucher has a cap

        Assert.True(NewService(setup).CreateVoucher(input).Ok);

        Voucher saved = Stored(setup, "FIX50");
        Assert.Equal("FIXED", saved.Type);
        Assert.Null(saved.MaxDiscount);
    }

    [Fact]
    public void An_empty_minimum_subtotal_means_zero()
    {
        using var setup = new RegistrationTestSetup();
        VoucherInput input = V10();
        input.MinSubtotal = null;

        Assert.True(NewService(setup).CreateVoucher(input).Ok);

        Assert.Equal(0m, Stored(setup, "V10").MinSubtotal);
    }

    // ---------- edit ----------

    [Fact]
    public void Edit_changes_the_fields_but_never_the_code()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());

        VoucherInput changes = V10();
        changes.Code = "OTHER";            // ignored: the code cannot be changed
        changes.Value = 15;
        changes.MaxDiscount = 40000;
        changes.MinSubtotal = 50000;
        changes.ValidTo = new DateOnly(2026, 12, 15);
        var result = service.UpdateVoucher("V10", changes);

        Assert.True(result.Ok);
        Assert.Equal(1, setup.Db.Vouchers.Count());
        Voucher saved = Stored(setup, "V10");
        Assert.Equal(15m, saved.Value);
        Assert.Equal(40000m, saved.MaxDiscount);
        Assert.Equal(50000m, saved.MinSubtotal);
        Assert.Equal(new DateOnly(2026, 12, 15), saved.ValidTo);
    }

    [Fact]
    public void Edit_with_a_bad_value_changes_nothing()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());

        VoucherInput changes = V10();
        changes.Value = 150;               // a percentage above 100
        var result = service.UpdateVoucher("V10", changes);

        Assert.False(result.Ok);
        Assert.Equal(10m, Stored(setup, "V10").Value);
    }

    [Fact]
    public void Edit_of_an_unknown_voucher_fails()
    {
        using var setup = new RegistrationTestSetup();

        var result = NewService(setup).UpdateVoucher("NOPE", V10());

        Assert.False(result.Ok);
        Assert.Contains("Voucher not found.", result.Errors);
    }

    [Fact]
    public void An_opened_voucher_shows_what_was_saved()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());

        var opened = service.GetVoucher("v10");   // the code is found in any letter case

        Assert.True(opened.Ok);
        Assert.Equal("V10", opened.Value!.Code);
        Assert.Equal(10m, opened.Value.Value);
        Assert.Equal(VoucherStates.Active, opened.Value.State);
    }

    // ---------- deactivate (soft delete) ----------

    [Fact]
    public void Deactivate_keeps_the_row_and_Reactivate_switches_it_on_again()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());

        Assert.True(service.DeactivateVoucher("V10").Ok);
        Assert.Equal(1, setup.Db.Vouchers.Count());          // never deleted
        Assert.False(Stored(setup, "V10").IsActive);

        Assert.True(service.ReactivateVoucher("V10").Ok);
        Assert.True(Stored(setup, "V10").IsActive);
    }

    [Fact]
    public void A_deactivated_voucher_is_refused_at_checkout_and_accepted_again_after_Reactivate()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());
        DateTime placedAt = new(2026, 11, 25, 12, 0, 0);

        Assert.Null(PricingEngine.CheckVoucher(Stored(setup, "V10"), 100000m, placedAt));

        service.DeactivateVoucher("V10");
        Assert.NotNull(PricingEngine.CheckVoucher(Stored(setup, "V10"), 100000m, placedAt));

        service.ReactivateVoucher("V10");
        Assert.Null(PricingEngine.CheckVoucher(Stored(setup, "V10"), 100000m, placedAt));
    }

    [Fact]
    public void Both_valid_days_are_included_at_checkout()
    {
        using var setup = new RegistrationTestSetup();
        NewService(setup).CreateVoucher(V10());
        Voucher v10 = Stored(setup, "V10");

        Assert.NotNull(PricingEngine.CheckVoucher(v10, 100000m, new DateTime(2026, 11, 19, 23, 59, 0)));  // day before
        Assert.Null(PricingEngine.CheckVoucher(v10, 100000m, new DateTime(2026, 11, 20, 0, 0, 0)));       // first day
        Assert.Null(PricingEngine.CheckVoucher(v10, 100000m, new DateTime(2026, 11, 30, 23, 59, 0)));     // last day
        Assert.NotNull(PricingEngine.CheckVoucher(v10, 100000m, new DateTime(2026, 12, 1, 0, 0, 0)));     // day after
    }

    [Fact]
    public void An_order_keeps_its_voucher_code_when_the_voucher_is_deactivated()
    {
        using var setup = AdminTestData.NewSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());

        var noodles = ReportTestData.AddItem(setup, "Noodles", 150000);
        Order order = ReportTestData.AddOrder(setup, "0901234567", OrderStatuses.Delivered, PaymentMethods.MoMo,
            new DateTime(2026, 11, 22, 12, 0, 0), 135000, (noodles, 1));
        Order stored = setup.Db.Orders.Single(o => o.OrderId == order.OrderId);
        stored.VoucherCode = "V10";
        setup.Db.SaveChanges();
        setup.Db.ChangeTracker.Clear();

        service.DeactivateVoucher("V10");

        Order reread = setup.Db.Orders.AsNoTracking().Single();
        Assert.Equal("V10", reread.VoucherCode);
        Assert.False(Stored(setup, reread.VoucherCode!).IsActive);   // the voucher row is still there
    }

    // ---------- list ----------

    [Fact]
    public void The_list_shows_what_a_customer_would_meet_today()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);

        service.CreateVoucher(V10());                                                    // 20 to 30 November: valid today

        VoucherInput future = V10();
        future.Code = "SOON";
        future.ValidFrom = new DateOnly(2026, 12, 1);
        future.ValidTo = new DateOnly(2026, 12, 31);
        service.CreateVoucher(future);                                                   // not started

        VoucherInput past = V10();
        past.Code = "OLD10";
        past.ValidFrom = new DateOnly(2026, 1, 1);
        past.ValidTo = new DateOnly(2026, 1, 31);
        service.CreateVoucher(past);                                                     // expired

        VoucherInput off = V10();
        off.Code = "OFF10";
        service.CreateVoucher(off);
        service.DeactivateVoucher("OFF10");                                              // switched off

        var states = service.ListVouchers(null, null).ToDictionary(v => v.Code, v => v.State);

        Assert.Equal(VoucherStates.Active, states["V10"]);
        Assert.Equal(VoucherStates.NotStarted, states["SOON"]);
        Assert.Equal(VoucherStates.Expired, states["OLD10"]);
        Assert.Equal(VoucherStates.Inactive, states["OFF10"]);
    }

    [Fact]
    public void The_list_can_be_searched_by_code_and_filtered_by_status()
    {
        using var setup = new RegistrationTestSetup();
        var service = NewService(setup);
        service.CreateVoucher(V10());
        VoucherInput fix = V10();
        fix.Code = "FIX50";
        fix.Type = "FIXED";
        fix.Value = 50000;
        service.CreateVoucher(fix);
        service.DeactivateVoucher("FIX50");

        Assert.Equal(2, service.ListVouchers(null, null).Count);
        Assert.Equal(new[] { "FIX50" }, service.ListVouchers("FIX", null).Select(v => v.Code).ToArray());
        Assert.Equal(new[] { "V10" }, service.ListVouchers(null, AccountStatus.Active).Select(v => v.Code).ToArray());
        Assert.Equal(new[] { "FIX50" }, service.ListVouchers(null, AccountStatus.Inactive).Select(v => v.Code).ToArray());
        Assert.Empty(service.ListVouchers("ZZZ", null));
    }
}
