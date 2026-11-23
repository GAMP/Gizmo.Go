using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Models.Reservation;

namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Reservations of the current user.
    /// </summary>
    public interface IReservationService
    {
        /// <summary>
        /// Gets the current and upcoming reservations, start ascending.
        /// </summary>
        Task<IReadOnlyList<Reservation>> GetCurrentAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the latest completed, canceled and expired reservations, newest first.
        /// </summary>
        /// <param name="limit">Maximum number of reservations.</param>
        Task<IReadOnlyList<Reservation>> GetCompletedAsync(int limit, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cancels a not started reservation owned by the user.
        /// </summary>
        Task<ReservationCancelResult> CancelAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Starts the online payment of the whole outstanding amount of a not paid reservation owned by the user.
        /// </summary>
        /// <param name="reservationId">Reservation id.</param>
        /// <param name="methodId">Online payment method id.</param>
        Task<ReservationPayResult> PayAsync(int reservationId, int methodId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the state of an own reservation payment (an abandoned one is cancelled by the server); null when the intent is unknown.
        /// </summary>
        /// <param name="intent">Payment intent id.</param>
        Task<PaymentIntentStatus?> GetPaymentStateAsync(Guid intent, CancellationToken cancellationToken = default);
    }
}
