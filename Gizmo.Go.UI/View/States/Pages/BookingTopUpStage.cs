namespace Gizmo.Go.UI.View.States.Pages
{
    /// <summary>
    /// The booking after its top up: a screen over the order.
    /// </summary>
    public enum BookingTopUpStage
    {
        /// <summary>
        /// No top up was made, or the order is shown again.
        /// </summary>
        None,

        /// <summary>
        /// The balance is topped up, the booking is being made.
        /// </summary>
        Confirming,

        /// <summary>
        /// The balance is topped up, the booking was not made.
        /// </summary>
        Refused
    }
}
