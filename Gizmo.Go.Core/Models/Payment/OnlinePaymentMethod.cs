namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// Online payment method the user can pay with.
    /// </summary>
    public sealed class OnlinePaymentMethod
    {
        /// <summary>
        /// Gets the method id.
        /// </summary>
        public int Id { get; init; }

        /// <summary>
        /// Gets the method name.
        /// </summary>
        public string Name { get; init; } = string.Empty;
    }
}
