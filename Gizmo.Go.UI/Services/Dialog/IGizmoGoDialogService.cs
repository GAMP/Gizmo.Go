using Gizmo.Client.UI;
using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.News;
using Gizmo.UI.Services;

namespace Gizmo.Go.UI.Services.Dialog
{
    public interface IGizmoGoDialogService : IDialogService
    {
        Task<AddDialogResult<UserAgreementResult>> ShowUserAgreementDialogAsync(
            UserAgreementDialogParameters userAgreementDialogParameters,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows a confirmation dialog. The result is <see cref="AddComponentResultCode.Ok"/> when confirmed;
        /// "Cancel", the close by an overlay click and a global cancellation give any other code.
        /// </summary>
        /// <param name="isDanger">Shows the confirm button in the danger color (irreversible actions).</param>
        Task<AddDialogResult<EmptyComponentResult>> ShowConfirmDialogAsync(
            string title,
            string text,
            string confirmText,
            bool isDanger = false,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the "How Ladder works" dialog.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowLadderInfoDialogAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the booking rules sheet with the specified title.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowRulesDialogAsync(
            string title,
            Func<CancellationToken, Task<BookingOptions>> loadOptions,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the confirmation sheet of an action that leaves the application. The result is
        /// <see cref="AddComponentResultCode.Ok"/> when confirmed, any other close gives another code.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowActionSheetAsync(
            string title, string text, string confirmText, CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the city choice. The result is <see cref="AddComponentResultCode.Ok"/> only when a city (or all cities)
        /// was chosen.
        /// </summary>
        Task<AddDialogResult<CitySheetResult>> ShowCitySheetAsync(
            IReadOnlyList<string> cities, string? selectedCity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the news sheet opened on the news.
        /// </summary>
        /// <param name="initialNews">The news itself when it is already loaded: it is shown while the list loads.</param>
        Task<AddDialogResult<EmptyComponentResult>> ShowNewsSheetAsync(
            int newsId, NewsItem? initialNews, Func<CancellationToken, Task<IReadOnlyList<NewsItem>>> loadNews,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the working hours of the club, which must have business hours.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowScheduleSheetAsync(Branch club, CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the texts of the club agreements.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowClubRulesSheetAsync(
            Func<CancellationToken, Task<IReadOnlyList<UserAgreement>>> loadAgreements, CancellationToken cancellationToken = default);

        Task<AddDialogResult<EmptyComponentResult>> ShowAboutTextDialogAsync(
            string title, string text, CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the "no options" dialog of the booking. "Choose another time" and "Close" give
        /// <see cref="AddComponentResultCode.Ok"/> with <see cref="BookingNoOptionsResult.LeaveBooking"/> false / true;
        /// the overlay click gives any other code.
        /// </summary>
        Task<AddDialogResult<BookingNoOptionsResult>> ShowBookingNoOptionsDialogAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the "host already taken" sheet of the booking with the hosts that are no longer free.
        /// </summary>
        /// <param name="hosts">Hosts that are no longer free.</param>
        Task<AddDialogResult<BookingHostTakenResult>> ShowBookingHostTakenDialogAsync(
            IReadOnlyList<BookingHostTakenItem> hosts,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the "Booked!" dialog with the summary of the reservation.
        /// </summary>
        /// <param name="hosts">Hosts, e.g. "PC 09, PC 15".</param>
        /// <param name="period">Date and time, e.g. "18 Mar · 09:00 – 12:00".</param>
        /// <param name="cost">Cost of the session, formatted.</param>
        Task<AddDialogResult<BookingSuccessResult>> ShowBookingSuccessDialogAsync(
            string hosts,
            string period,
            string cost,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the payment sheet (top up, payment of a reservation, payment of a booking) and waits until it is left.
        /// </summary>
        Task<PaymentDialogResult> ShowPaymentDialogAsync(
            PaymentRequest request,
            CancellationToken cancellationToken = default);
    }
}
