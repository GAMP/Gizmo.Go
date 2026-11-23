namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// Result of starting an online top up.
    /// </summary>
    public sealed class DepositResult
    {
        /// <summary>
        /// Gets the result code.
        /// </summary>
        public DepositResultCode Code { get; init; }

        /// <summary>
        /// Gets the started payment; set on <see cref="DepositResultCode.Success"/>.
        /// </summary>
        public PaymentStart? Payment { get; init; }
    }
}
