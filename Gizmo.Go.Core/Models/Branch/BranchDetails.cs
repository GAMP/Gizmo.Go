using Gizmo.Go.Core.Models.Booking;

namespace Gizmo.Go.Core.Models.Branch
{
    /// <summary>
    /// Active branch (club) with its computer counts and host group names.
    /// </summary>
    public sealed class BranchDetails
    {
        /// <summary>
        /// Gets or sets the branch.
        /// </summary>
        public required Branch Branch { get; init; }

        /// <summary>
        /// Gets or sets the number of non-deleted computers in the branch.
        /// </summary>
        public int TotalComputers { get; init; }

        /// <summary>
        /// Gets or sets the number of computers free now.
        /// </summary>
        public int FreeComputers { get; init; }

        public int TotalDevices { get; init; }

        public int FreeDevices { get; init; }

        /// <summary>
        /// Gets or sets the names of the host groups that have computers, ordered by name.
        /// </summary>
        public IReadOnlyList<string> HostGroups { get; init; } = [];

        /// <summary>
        /// Gets gallery photo URLs in display order.
        /// </summary>
        public IReadOnlyList<string> PhotoUrls { get; init; } = [];

        /// <summary>
        /// Gets indicative hourly prices included in the club details response when available.
        /// </summary>
        public BookingPriceSummary? PriceSummary { get; init; }
    }
}
