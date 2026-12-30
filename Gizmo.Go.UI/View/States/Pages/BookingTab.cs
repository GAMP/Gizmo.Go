using Gizmo.Go.Core.Models.Booking;

namespace Gizmo.Go.UI.View.States.Pages
{
    /// <summary>
    /// A tab of the host map: a hall of the club or the hosts outside the halls.
    /// </summary>
    public sealed class BookingTab
    {
        /// <summary>
        /// Gets the tab key: the hall id or <see cref="OtherKey"/>.
        /// </summary>
        public int Key { get; init; }

        /// <summary>
        /// Gets the tab name.
        /// </summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Gets the hosts of the tab with their place on the map.
        /// </summary>
        public IReadOnlyList<BookingTabHost> Hosts { get; init; } = [];

        /// <summary>
        /// Key of the tab with the hosts that are in no hall.
        /// </summary>
        public const int OtherKey = 0;
    }

    /// <summary>
    /// A host of a tab with its place on the map.
    /// </summary>
    public sealed class BookingTabHost
    {
        /// <summary>
        /// Gets the host.
        /// </summary>
        public required BookingHost Host { get; init; }

        /// <summary>
        /// Gets the map row, from 0.
        /// </summary>
        public int Row { get; init; }

        /// <summary>
        /// Gets the map column, from 0.
        /// </summary>
        public int Column { get; init; }
    }

    /// <summary>
    /// Rules the user accepts before the first booking in a club and again when they change.
    /// </summary>
    public enum BookingRulesStep
    {
        /// <summary>
        /// Nothing to accept.
        /// </summary>
        None,

        /// <summary>
        /// The rules of the club (its agreements).
        /// </summary>
        Club,

        /// <summary>
        /// The rules of the booking (built from the reservation options).
        /// </summary>
        Booking
    }

    /// <summary>
    /// Which part of the cost the user pays when booking.
    /// </summary>
    public enum BookingAmountKind
    {
        /// <summary>
        /// The whole total.
        /// </summary>
        Full,

        /// <summary>
        /// The minimum payment of the offer (may be 0).
        /// </summary>
        Minimum
    }

    /// <summary>
    /// How the user pays the booking.
    /// </summary>
    public enum BookingPaymentMethodKind
    {
        /// <summary>
        /// From the club balance (deposit); a missing amount is topped up first.
        /// </summary>
        Balance,

        /// <summary>
        /// Pay the whole amount online at the booking.
        /// </summary>
        Pay
    }
}
