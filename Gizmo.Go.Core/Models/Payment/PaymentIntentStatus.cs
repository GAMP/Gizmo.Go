namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// Current state of a payment intent of the user.
    /// </summary>
    public sealed class PaymentIntentStatus
    {
        /// <summary>
        /// Gets the payment intent id.
        /// </summary>
        public Guid Intent { get; init; }

        /// <summary>
        /// Gets the intent state.
        /// </summary>
        public GoPaymentIntentState State { get; init; }
    }
}
