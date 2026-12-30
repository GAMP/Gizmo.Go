using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.UI.Helpers;

namespace Gizmo.Go.UI.Components.Map
{
    /// <summary>
    /// Club point shown on the map; <see cref="IsOpen"/> is null for a club without business hours (no state is shown).
    /// </summary>
    public sealed record ClubMapMarker(int Id, decimal Latitude, decimal Longitude, string Name, string? Address, bool? IsOpen)
    {
        /// <summary>
        /// Creates the marker of a club that has a point.
        /// </summary>
        public static ClubMapMarker Create(Branch club) =>
            new(club.Id, club.Latitude, club.Longitude, club.Name, club.Address, BranchScheduleHelper.IsOpen(club, DateTime.UtcNow));
    }
}
