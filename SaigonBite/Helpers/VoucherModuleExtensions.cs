using SaigonBite.Services;
using SaigonBite.Validators;

namespace SaigonBite.Helpers;

public static class VoucherModuleExtensions
{
    /// <summary>
    /// Registers the Admin Vouchers page (voucher service and, from the Add step on, its validator).
    /// Program.cs calls it once: builder.Services.AddVoucherModule();
    /// IVoucherRepository is registered by AddOrderModule already, because checkout uses it too.
    /// </summary>
    public static IServiceCollection AddVoucherModule(this IServiceCollection services)
    {
        services.AddSingleton<IVoucherValidator, VoucherValidator>();
        services.AddScoped<IVoucherService, VoucherService>();
        return services;
    }
}
