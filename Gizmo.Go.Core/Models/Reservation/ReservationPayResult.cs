using Gizmo.Go.Core.Models.Payment;

namespace Gizmo.Go.Core.Models.Reservation
{
    /// <summary>
    /// Result of starting the online payment of a reservation.
    /// </summary>
    public sealed class ReservationPayResult
    {
        /// <summary>
        /// Gets the result code.
        /// </summary>
        public ReservationPayResultCode Code { get; init; }

        /// <summary>
        /// Gets the payment; set on <see cref="ReservationPayResultCode.Success"/> and <see cref="ReservationPayResultCode.PaymentInProgress"/>.
        /// </summary>
        public PaymentStart? Payment { get; init; }
    }
}
