namespace Gizmo.Go.Core.Models.Reservation
{
    /// <summary>
    /// Result code of starting the online payment of a reservation.
    /// </summary>
    public enum ReservationPayResultCode
    {
        /// <summary>
        /// The payment is started.
        /// </summary>
        Success,

        /// <summary>
        /// The reservation cannot be paid online (not found, not owned, not waiting or not unpaid).
        /// </summary>
        NotPayable,

        /// <summary>
        /// A payment of the reservation is already pending; it is returned as the payment.
        /// </summary>
        PaymentInProgress
    }
}
