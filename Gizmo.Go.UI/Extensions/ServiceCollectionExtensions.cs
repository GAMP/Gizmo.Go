using Gizmo.Go.Core.Services.Notification;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.Go.UI.Services.Notification;
using Gizmo.Go.UI.Services.Payment;
using Gizmo.Go.UI.Services.PasswordRecovery;
using Gizmo.Go.UI.Services.Profile;
using Gizmo.Go.UI.Services.Registration;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddGizmoGoUI(this IServiceCollection services)
        {
            services.AddSingleton<IRegistrationSessionService, RegistrationSessionService>();
            services.AddSingleton<IRegistrationCompletionService, RegistrationCompletionService>();
            services.AddSingleton<IPasswordRecoverySessionService, PasswordRecoverySessionService>();
            services.AddSingleton<IProfileCompletionSessionService, ProfileCompletionSessionService>();
            services.AddSingleton<IUserLoginStatusService, UserLoginStatusService>();
            services.AddSingleton<IProfilePictureService, ProfilePictureService>();
            services.AddSingleton<IAuthOptionsService, AuthOptionsService>();
            services.AddSingleton<IAuthFlowService, AuthFlowService>();
            services.AddSingleton<IUserBalanceStateService, UserBalanceStateService>();
            services.AddSingleton<IDeviceLocationService, DeviceLocationService>();
            services.AddSingleton<IUserNotificationsService, UserNotificationsService>();
            services.AddSingleton<IPaymentSessionService, PaymentSessionService>();
            services.AddSingleton<IClubContactService, ClubContactService>();
            services.AddSingleton<IBookingRulesService, BookingRulesService>();

            services.AddSingleton<GizmoGoNotificationsService>();
            services.AddSingleton<IGizmoGoNotificationsService>(sp => sp.GetRequiredService<GizmoGoNotificationsService>());
            services.AddSingleton<INotificationsService>(sp => sp.GetRequiredService<GizmoGoNotificationsService>());
            services.AddSingleton<NotificationsHostViewState>();
            services.AddSingleton<NotificationsHostViewService>();
            // constructed on startup so it subscribes to NotificationsChanged before the first toast is shown
            services.AddSingleton<IViewService>(sp => sp.GetRequiredService<NotificationsHostViewService>());

            services.AddSingleton<GizmoGoDialogService>();
            services.AddSingleton<IGizmoGoDialogService>(sp => sp.GetRequiredService<GizmoGoDialogService>());
            services.AddSingleton<IDialogService>(sp => sp.GetRequiredService<GizmoGoDialogService>());
            services.AddSingleton<DialogHostViewState>();
            services.AddSingleton<DialogHostViewStateService>();
            // constructed on startup so it subscribes to DialogChanged before the first dialog is shown
            services.AddSingleton<IViewService>(sp => sp.GetRequiredService<DialogHostViewStateService>());

            return services;
        }
    }
}
