using Gizmo.Go.Core.Configuration;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Provider.Platform.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Gizmo.Go.Provider.Platform.Extensions
{
    /// <summary>
    /// Platform provider service collection extensions.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds Gizmo Go platform provider services.
        /// </summary>
        public static IServiceCollection AddGizmoGoPlatform(this IServiceCollection services)
        {
            services.AddHttpClient("GizmoGoPlatform", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<GizmoGoSettings>>().Value;

                if (!string.IsNullOrWhiteSpace(settings.BackendUrl))
                    client.BaseAddress = new Uri(settings.BackendUrl);
            });

            services.AddSingleton<IAuthService, PlatformAuthService>();
            services.AddSingleton<IBranchProvider, PlatformBranchProvider>();
            services.AddSingleton<ILadderService, PlatformLadderService>();
            services.AddSingleton<IUserBalanceService, PlatformUserBalanceService>();
            services.AddSingleton<IReservationService, PlatformReservationService>();
            services.AddSingleton<IBookingService, PlatformBookingService>();
            services.AddSingleton<IPaymentService, PlatformPaymentService>();
            services.AddSingleton<IHostLoginService, PlatformHostLoginService>();
            services.AddSingleton<INewsService, PlatformNewsService>();
            services.AddSingleton<IUserRegistrationService, PlatformUserRegistrationService>();
            services.AddSingleton<IPasswordRecoveryService, PlatformPasswordRecoveryService>();
            services.AddSingleton<IPhoneValidationService, PlatformPhoneValidationService>();
            services.AddSingleton<IMobileOptionsService, PlatformMobileOptionsService>();
            services.AddSingleton<IUserProfileService, PlatformUserProfileService>();
            services.AddSingleton<IPendingUserAgreementsService, PlatformPendingUserAgreementsService>();
            services.AddSingleton<IUserAgreementsService, PlatformUserAgreementsService>();
            services.AddSingleton<IUserEventsService, PlatformUserEventsService>();

            return services;
        }
    }
}
