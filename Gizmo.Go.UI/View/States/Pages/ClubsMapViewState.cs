using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.UI.Components.Map;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages
{
    [Register()]
    public sealed class ClubsMapViewState : ViewStateBase
    {
        /// <summary>
        /// Gets the active map provider; <see cref="GoMapProvider.None"/> until the options are loaded.
        /// </summary>
        public GoMapProvider MapProvider { get; internal set; }

        public string? MapApiKey { get; internal set; }

        /// <summary>
        /// Gets all active clubs.
        /// </summary>
        public ViewBlock<IReadOnlyList<Branch>> Clubs { get; } = new();

        /// <summary>
        /// Gets the selected city; null means all cities.
        /// </summary>
        public string? SelectedCity { get; internal set; }

        /// <summary>
        /// Gets the text of the search input.
        /// </summary>
        public string SearchText { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the search text the results are built from (the input text after the debounce).
        /// </summary>
        public string AppliedSearchText { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the club whose card is open on the map.
        /// </summary>
        public int? SelectedClubId { get; internal set; }

        /// <summary>
        /// Gets the club the camera centers on when the map is created.
        /// </summary>
        public int? FocusClubId { get; internal set; }

        public DeviceLocationState LocationState { get; internal set; }

        public DevicePosition? UserPosition { get; internal set; }

        /// <summary>
        /// Gets the distinct cities of the loaded clubs (trimmed, case-insensitive, by name).
        /// </summary>
        public IReadOnlyList<string> Cities => (Clubs.Value ?? [])
            .Select(club => club.City?.Trim())
            .Where(city => !string.IsNullOrEmpty(city))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        /// <summary>
        /// Gets the clubs of the selected city; all clubs when no city is selected.
        /// </summary>
        public IReadOnlyList<Branch> ShownClubs => SelectedCity is not { } city
            ? Clubs.Value ?? []
            : (Clubs.Value ?? []).Where(club => string.Equals(club.City?.Trim(), city, StringComparison.OrdinalIgnoreCase)).ToList();

        /// <summary>
        /// Gets whether the result list replaces the map.
        /// </summary>
        public bool IsSearchMode => AppliedSearchText.Length > 0;

        /// <summary>
        /// Gets the clubs of the selected city whose name or address contains the search text (case-insensitive); clubs without
        /// a point are included.
        /// </summary>
        public IReadOnlyList<Branch> SearchResults => ShownClubs
            .Where(club => club.Name.Contains(AppliedSearchText, StringComparison.CurrentCultureIgnoreCase)
                           || (club.Address?.Contains(AppliedSearchText, StringComparison.CurrentCultureIgnoreCase) ?? false))
            .ToList();

        /// <summary>
        /// Gets the clubs of the selected city that have a point.
        /// </summary>
        public IReadOnlyList<ClubMapMarker> Markers => ShownClubs
            .Where(GeoHelper.HasPoint)
            .Select(club => new ClubMapMarker(club.Id, club.Latitude, club.Longitude, club.Name, BranchScheduleHelper.IsOpen(club, DateTime.UtcNow)))
            .ToList();

        /// <summary>
        /// Gets the club of the open card; null when none is selected.
        /// </summary>
        public Branch? SelectedClub => SelectedClubId is { } id ? ShownClubs.FirstOrDefault(club => club.Id == id) : null;
    }
}
