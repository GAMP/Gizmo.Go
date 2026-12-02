using Gizmo.Client.UI;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.UI.Services;

namespace Gizmo.Go.UI.Services.Dialog
{
    public interface IGizmoGoDialogService : IDialogService
    {
        Task<AddDialogResult<UserAgreementResult>> ShowUserAgreementDialogAsync(
            UserAgreementDialogParameters userAgreementDialogParameters,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Shows an agreement for reading only: no accept checkbox, a single close button.
        /// </summary>
        Task<AddDialogResult<UserAgreementResult>> ShowReadOnlyUserAgreementDialogAsync(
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
        /// Shows a rules dialog (club rules, booking rules) with the specified title.
        /// </summary>
        Task<AddDialogResult<EmptyComponentResult>> ShowRulesDialogAsync(
            string title,
            Func<CancellationToken, Task<BookingOptions>> loadOptions,
            CancellationToken cancellationToken = default);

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
