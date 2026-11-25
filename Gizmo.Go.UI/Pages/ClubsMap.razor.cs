using System.Globalization;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.View.Services.Pages;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Pages
{
    public partial class ClubsMap : ComponentBase, IDisposable
    {
        [Inject]
        private ClubsMapViewState ClubsMapViewState { get; set; } = null!;

        [Inject]
        private ClubsMapViewService ClubsMapViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        /// <summary>
        /// Gets or sets the id of the club selected on the map. The query value is a string parsed in
        /// <see cref="OnParametersSet"/>: an invalid value selects nothing instead of failing the page.
        /// </summary>
        [SupplyParameterFromQuery(Name = "id")]
        public string? ClubId { get; set; }

        protected override void OnInitialized()
        {
            this.SubscribeChange(ClubsMapViewState);
            base.OnInitialized();
        }

        protected override async Task OnInitializedAsync()
        {
            await ClubsMapViewService.EnsureLoadedAsync();
            await base.OnInitializedAsync();
        }

        protected override void OnParametersSet()
        {
            int? id = int.TryParse(ClubId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedId) ? parsedId : null;

            ClubsMapViewService.SetRequestedClub(id);
            base.OnParametersSet();
        }

        public void Dispose()
        {
            this.UnsubscribeChange(ClubsMapViewState);
        }

        private Task CloseAsync() => ClubsMapViewService.CloseAsync(NavigationManager.HistoryEntryState);

        private Task OnSearchInput(ChangeEventArgs e) => ClubsMapViewService.SetSearchTextAsync(e.Value?.ToString());

        // the distance badge shows only when the position of the device is known and the club has a point
        private string? GetDistanceText(Branch club) =>
            ClubsMapViewState.UserPosition is { } position && GeoHelper.HasPoint(club)
                ? GeoHelper.FormatDistance(LocalizationService, GeoHelper.DistanceKm(position, club))
                : null;
    }
}
