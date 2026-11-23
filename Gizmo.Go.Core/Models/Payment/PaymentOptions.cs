namespace Gizmo.Go.Core.Models.Payment
{
    /// <summary>
    /// Online top up options of the club: presets, limits and the enabled online payment methods.
    /// </summary>
    public sealed class PaymentOptions
    {
        /// <summary>
        /// Gets the preset top up amounts in display order.
        /// </summary>
        public IReadOnlyList<decimal> Presets { get; init; } = [];

        /// <summary>
        /// Gets whether the user may enter any amount.
        /// </summary>
        public bool IsCustomValueAllowed { get; init; }

        /// <summary>
        /// Gets the minimum custom amount.
        /// </summary>
        public decimal? MinimumValue { get; init; }

        /// <summary>
        /// Gets the maximum custom amount.
        /// </summary>
        public decimal? MaximumValue { get; init; }

        /// <summary>
        /// Gets the enabled online payment methods in display order.
        /// </summary>
        public IReadOnlyList<OnlinePaymentMethod> Methods { get; init; } = [];
    }
}
