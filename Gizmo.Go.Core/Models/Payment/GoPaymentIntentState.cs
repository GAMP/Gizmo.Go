namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// State of a payment intent, with the values of the server.
    /// </summary>
    public enum GoPaymentIntentState
    {
        /// <summary>
        /// Waiting for the payment.
        /// </summary>
        Pending = 0,

        /// <summary>
        /// Paid and applied.
        /// </summary>
        Completed = 1,

        /// <summary>
        /// Failed.
        /// </summary>
        Failed = 2,

        /// <summary>
        /// Expired.
        /// </summary>
        Expired = 3,

        /// <summary>
        /// Canceled.
        /// </summary>
        Cancelled = 4,

        /// <summary>
        /// Paid at the provider, not applied yet.
        /// </summary>
        Captured = 5,

        /// <summary>
        /// Declined by the provider.
        /// </summary>
        Declined = 6
    }
}
