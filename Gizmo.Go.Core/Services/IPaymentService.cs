using Gizmo.Go.Core.Models.Payment;

namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Online top up of the balance of the current user.
    /// </summary>
    public interface IPaymentService
    {
        /// <summary>
        /// Gets the top up options and the enabled online payment methods.
        /// </summary>
        Task<PaymentOptions> GetOptionsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Starts an online top up of the user balance.
        /// </summary>
        /// <param name="amount">Amount to top up.</param>
        /// <param name="methodId">Online payment method id.</param>
        Task<DepositResult> CreateDepositAsync(decimal amount, int methodId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the state of an own payment intent; null when the intent is unknown.
        /// </summary>
        Task<PaymentIntentStatus?> GetStateAsync(Guid intent, CancellationToken cancellationToken = default);

        /// <summary>
        /// Cancels an own pending top up and returns the resulting state; null when the intent is unknown.
        /// </summary>
        Task<PaymentIntentStatus?> CancelAsync(Guid intent, CancellationToken cancellationToken = default);
    }
}
