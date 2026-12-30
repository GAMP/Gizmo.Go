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
        /// Gets the club the camera centers on instead of showing all the points.
        /// </summary>
        public int? FocusClubId { get; internal set; }

        /// <summary>
        /// Gets the number of the last request to move the camera to the focused club or to all the points.
        /// </summary>
        public int CameraRequest { get; internal set; }

        public ClubsMapPanel Panel { get; internal set; }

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
        /// Gets whether the results do not follow the input text yet.
        /// </summary>
        public bool IsSearchPending => SearchText.Trim() != AppliedSearchText;

        /// <summary>
        /// Gets the clubs of the selected city whose name or address contains the search text (case-insensitive); clubs without
        /// a point are included. Without a text these are all the clubs of the city.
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
            .Select(ClubMapMarker.Create)
            .ToList();

        /// <summary>
        /// Gets the city points of a distant zoom; empty while a city is selected and when there is only one point. A club
        /// without a city is a point of its own.
        /// </summary>
        public IReadOnlyList<ClubMapCity> CityPoints
        {
            get
            {
                if (SelectedCity is not null)
                    return [];

                var points = (Clubs.Value ?? [])
                    .Where(GeoHelper.HasPoint)
                    .GroupBy(club => string.IsNullOrWhiteSpace(club.City) ? $"#{club.Id}" : club.City.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(group =>
                    {
                        var first = group.First();
                        var label = string.IsNullOrWhiteSpace(first.City) ? first.Name : first.City.Trim();
                        var count = group.Count();

                        return new ClubMapCity(label, group.Average(club => club.Latitude), group.Average(club => club.Longitude), count, count == 1 ? first.Id : null);
                    })
                    .ToList();

                return points.Count > 1 ? points : [];
            }
        }

        /// <summary>
        /// Gets the club of the open card; null when none is selected.
        /// </summary>
        public Branch? SelectedClub => SelectedClubId is { } id ? ShownClubs.FirstOrDefault(club => club.Id == id) : null;
    }
}
