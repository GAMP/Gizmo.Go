using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.Core.Models.Settings;

namespace Gizmo.Go.UI.Services.Common
{
    /// <summary>
    /// Acceptance of the club and booking rules before a booking. It is kept on the device, per user and club; the server
    /// does not know about it.
    /// </summary>
    public interface IBookingRulesService
    {
        /// <summary>
        /// Gets the values that identify the current rules; <see cref="BookingRulesAcceptance.ClubRules"/> is null when the
        /// club has no agreements.
        /// </summary>
        BookingRulesAcceptance GetCurrent(IReadOnlyList<UserAgreement> agreements, BookingOptions options);

        /// <summary>
        /// Gets what the current user has accepted in the club; empty when nothing.
        /// </summary>
        Task<BookingRulesAcceptance> GetAcceptedAsync(int clubId);

        /// <summary>
        /// Stores what the current user has accepted in the club.
        /// </summary>
        Task AcceptAsync(int clubId, BookingRulesAcceptance accepted);
    }
}
