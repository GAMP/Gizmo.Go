namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// Result code of starting an online top up.
    /// </summary>
    public enum DepositResultCode
    {
        /// <summary>
        /// The payment is started.
        /// </summary>
        Success,

        /// <summary>
        /// The amount is not allowed (zero, a custom amount, below the minimum or above the maximum).
        /// </summary>
        InvalidAmount,

        /// <summary>
        /// The payment method is not available.
        /// </summary>
        MethodUnavailable,

        /// <summary>
        /// The payment provider could not start the payment.
        /// </summary>
        Failed
    }
}
