namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// A started online payment: the payment page the user pays on.
    /// </summary>
    public sealed class PaymentStart
    {
        /// <summary>
        /// Gets the payment intent id.
        /// </summary>
        public Guid Intent { get; init; }

        /// <summary>
        /// Gets the provider payment page url.
        /// </summary>
        public string PaymentUrl { get; init; } = string.Empty;

        /// <summary>
        /// Gets the amount to pay.
        /// </summary>
        public decimal Amount { get; init; }
    }
}
