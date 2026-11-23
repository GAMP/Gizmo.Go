using Gizmo.Go.Core.Models.Payment;

namespace Gizmo.Go.Core.Models.Booking
{
    /// <summary>
    /// Result of booking an offer.
    /// </summary>
    public sealed class BookingResult
    {
        /// <summary>
        /// Gets the result code.
        /// </summary>
        public BookingResultCode Code { get; init; }

        /// <summary>
        /// Gets the created reservation id; set on <see cref="BookingResultCode.Success"/> and <see cref="BookingResultCode.PaymentNotStarted"/>.
        /// </summary>
        public int? ReservationId { get; init; }

        /// <summary>
        /// Gets the started online payment of the reservation; set when the booking was made with a payment method.
        /// </summary>
        public PaymentStart? Payment { get; init; }

        /// <summary>
        /// Gets the ids of the hosts that are no longer free.
        /// </summary>
        public IReadOnlyList<int> UnavailableHostIds { get; init; } = [];
    }
}
