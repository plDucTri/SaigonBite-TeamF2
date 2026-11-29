using SaigonBite.Helpers;
using SaigonBite.Services;
using SaigonBite.Validators;

namespace SaigonBite.Tests.Validators;

/// <summary>Voucher rules (BR9): the form must not let a bad voucher into the database.</summary>
public class VoucherValidatorTests
{
    private readonly VoucherValidator _validator = new();

    // A good percentage voucher (V10 of the workbook). Each test changes one thing.
    private static VoucherInput Good() => new()
    {
        Code = "V10",
        Type = VoucherTypes.Percent,
        Value = 10,
        MaxDiscount = 30000,
        MinSubtotal = 100000,
        ValidFrom = new DateOnly(2026, 11, 20),
        ValidTo = new DateOnly(2026, 11, 30)
    };

    private IReadOnlyList<string> Check(VoucherInput input, bool checkCode = true) => _validator.Validate(input, checkCode);

    [Fact]
    public void A_good_percentage_voucher_has_no_errors()
    {
        Assert.Empty(Check(Good()));
    }

    [Fact]
    public void A_good_fixed_voucher_has_no_errors()
    {
        VoucherInput input = Good();
        input.Code = "FIX50";
        input.Type = VoucherTypes.Fixed;
        input.Value = 50000;
        input.MaxDiscount = null;
        input.MinSubtotal = 0;

        Assert.Empty(Check(input));
    }

    [Theory]
    [InlineData("V1", false)]                               // 2 characters: too short
    [InlineData("V10", true)]                               // 3 characters: shortest
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ1234", true)]    // 30 characters: longest
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ12345", false)]  // 31 characters: too long
    [InlineData("V 10", false)]                             // space
    [InlineData("V_10", false)]                             // underscore
    [InlineData("SUMMER-10", true)]                         // hyphen is fine
    [InlineData("", false)]
    public void Code_length_and_characters(string code, bool valid)
    {
        VoucherInput input = Good();
        input.Code = code;

        Assert.Equal(valid, Check(input).Count == 0);
    }

    [Fact]
    public void An_empty_code_is_refused()
    {
        VoucherInput input = Good();
        input.Code = null;

        Assert.Contains("Voucher code must have 3 to 30 letters, digits or hyphens.", Check(input));
    }

    [Fact]
    public void The_code_is_not_checked_on_an_edit()
    {
        VoucherInput input = Good();
        input.Code = "";

        Assert.Empty(Check(input, checkCode: false));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    [InlineData(-5, false)]
    public void Percentage_value_must_be_between_1_and_100(int value, bool valid)
    {
        VoucherInput input = Good();
        input.Value = value;

        Assert.Equal(valid, Check(input).Count == 0);
    }

    [Fact]
    public void An_empty_value_is_refused()
    {
        VoucherInput input = Good();
        input.Value = null;

        Assert.Contains("Value must be more than 0.", Check(input));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(50000, true)]
    [InlineData(1000000000, true)]      // the biggest accepted amount
    [InlineData(1000000001, false)]
    public void Fixed_value_must_be_more_than_0_and_not_too_large(int value, bool valid)
    {
        VoucherInput input = Good();
        input.Type = VoucherTypes.Fixed;
        input.MaxDiscount = null;
        input.Value = value;

        Assert.Equal(valid, Check(input).Count == 0);
    }

    [Fact]
    public void A_fixed_amount_must_be_whole_VND()
    {
        VoucherInput input = Good();
        input.Type = VoucherTypes.Fixed;
        input.MaxDiscount = null;
        input.Value = 50000.5m;

        Assert.Contains("A fixed amount must be a whole number of VND.", Check(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("AMOUNT")]
    [InlineData("percent")]    // the service upper-cases the type before the check
    public void Type_must_be_PERCENT_or_FIXED(string type)
    {
        VoucherInput input = Good();
        input.Type = type;

        Assert.Contains("Type must be Percentage or Fixed amount.", Check(input));
    }

    [Theory]
    [InlineData(null, true)]    // left empty: no cap
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void Maximum_discount_is_empty_or_more_than_0(int? maxDiscount, bool valid)
    {
        VoucherInput input = Good();
        input.MaxDiscount = maxDiscount;

        Assert.Equal(valid, Check(input).Count == 0);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(100000, true)]
    public void Minimum_subtotal_cannot_be_negative(int minSubtotal, bool valid)
    {
        VoucherInput input = Good();
        input.MinSubtotal = minSubtotal;

        Assert.Equal(valid, Check(input).Count == 0);
    }

    [Fact]
    public void One_day_voucher_is_allowed()
    {
        VoucherInput input = Good();
        input.ValidFrom = new DateOnly(2026, 11, 20);
        input.ValidTo = new DateOnly(2026, 11, 20);

        Assert.Empty(Check(input));
    }

    [Fact]
    public void Last_day_before_first_day_is_refused()
    {
        VoucherInput input = Good();
        input.ValidFrom = new DateOnly(2026, 11, 20);
        input.ValidTo = new DateOnly(2026, 11, 19);

        Assert.Contains("The last valid day must not be before the first valid day.", Check(input));
    }

    [Fact]
    public void Both_dates_are_required()
    {
        VoucherInput noStart = Good();
        noStart.ValidFrom = null;
        VoucherInput noEnd = Good();
        noEnd.ValidTo = null;

        Assert.Contains("Enter the first and the last valid day.", Check(noStart));
        Assert.Contains("Enter the first and the last valid day.", Check(noEnd));
    }
}
