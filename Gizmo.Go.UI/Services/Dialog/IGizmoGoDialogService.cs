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
        /// Shows a sheet with a text and one action. The result is
        /// <see cref="AddComponentResultCode.Ok"/> when confirmed, any other close gives another code.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowActionSheetAsync(
            string title, string text, string confirmText,
            bool hasCancel = true, CancellationToken cancellationToken = default);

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
        /// Shows the "host already taken" sheet of the booking with the hosts that are no longer free.
        /// </summary>
        /// <param name="hosts">Hosts that are no longer free.</param>
        /// <param name="hasOtherHosts">Whether other selected hosts are still free.</param>
        Task<AddDialogResult<BookingHostTakenResult>> ShowBookingHostTakenDialogAsync(
            IReadOnlyList<BookingHostTakenItem> hosts,
            bool hasOtherHosts,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the sheet with the summary of the new reservation.
        /// </summary>
        /// <param name="session">The booked session.</param>
        /// <param name="paidAmount">The paid part of the order.</param>
        /// <param name="isPaidOnline">Whether the order is paid with an online payment.</param>
        Task<AddDialogResult<BookingSuccessResult>> ShowBookingSuccessDialogAsync(
            PaymentSession session,
            decimal paidAmount,
            bool isPaidOnline,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows the payment sheet (top up, payment of a reservation, payment of a booking) and waits until it is left.
        /// </summary>
        Task<PaymentDialogResult> ShowPaymentDialogAsync(
            PaymentRequest request,
            CancellationToken cancellationToken = default);
    }
}
