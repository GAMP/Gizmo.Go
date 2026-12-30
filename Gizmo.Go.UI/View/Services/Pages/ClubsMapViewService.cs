using Gizmo.Go.Core.Models.Auth;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Notification;
using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Core.Services.Notification;
using Gizmo.Go.UI.Components.Map;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services.Pages
{
    /// <summary>
    /// "Clubs on the map": the map of the clubs with a point, the panel with the search over the loaded clubs and the city
    /// choice, and the club card. The only club is always selected. A return to the screen reloads the clubs and keeps the selection while the club still exists.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.ClubsMapRoute)]
    public sealed class ClubsMapViewService : ViewStateServiceBase<ClubsMapViewState>
    {
        private static readonly TimeSpan SearchDebounce = TimeSpan.FromMilliseconds(300);

        private readonly IAuthService _authService;
        private readonly IMobileOptionsService _mobileOptionsService;
        private readonly IBranchProvider _branchProvider;
        private readonly IDeviceLocationService _locationService;
        private readonly IClubContactService _contactService;
        private readonly IGizmoGoNotificationsService _notificationsService;
        private readonly ILocalizationService _localizationService;
        private readonly NavigationService _navigationService;

        private CancellationTokenSource? _loadCts;
        private CancellationTokenSource? _searchCts;

        // the club of the query (?id=), selected once the clubs are loaded
        private int? _requestedClubId;

        public ClubsMapViewService(
            ClubsMapViewState viewState,
            ILogger<ClubsMapViewService> logger,
            IServiceProvider serviceProvider,
            IAuthService authService,
            IMobileOptionsService mobileOptionsService,
            IBranchProvider branchProvider,
            IDeviceLocationService locationService,
            IClubContactService contactService,
            IGizmoGoNotificationsService notificationsService,
            ILocalizationService localizationService,
            NavigationService navigationService) : base(viewState, logger, serviceProvider)
        {
            _authService = authService;
            _mobileOptionsService = mobileOptionsService;
            _branchProvider = branchProvider;
            _locationService = locationService;
            _contactService = contactService;
            _notificationsService = notificationsService;
            _localizationService = localizationService;
            _navigationService = navigationService;
        }

        /// <summary>
        /// Loads the screen when it was opened without a navigation event (a direct url).
        /// </summary>
        public Task EnsureLoadedAsync() => _loadCts is null ? LoadAsync() : Task.CompletedTask;

        /// <summary>
        /// Sets the club of the query that is selected on the map; a club that is unknown or has no point is ignored.
        /// </summary>
        public void SetRequestedClub(int? clubId)
        {
            if (_requestedClubId == clubId)
                return;

            _requestedClubId = clubId;
            ApplyRequestedClub();
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Reloads the clubs.
        /// </summary>
        public Task ReloadClubsAsync() => LoadClubsAsync(GetLoadToken());

        /// <summary>
        /// Shows the clubs of the city (null shows all clubs); the card of a club of another city closes. A choice in the open
        /// panel returns to the results.
        /// </summary>
        public void SelectCity(string? city)
        {
            ViewState.SelectedCity = city;

            if (ViewState.Panel == ClubsMapPanel.Cities)
                ViewState.Panel = ClubsMapPanel.Results;

            // the camera fits the clubs of the new city instead of staying on the club of the query
            ViewState.FocusClubId = null;
            ClearSelectionOfHiddenClub();
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Opens a city point: the only club of it or all its clubs.
        /// </summary>
        public void OpenCityPoint(ClubMapCity point)
        {
            if (point.ClubId is { } clubId)
                FocusClub(clubId);
            else
                SelectCity(point.Label);
        }

        /// <summary>
        /// Shows all the clubs of all cities on the map.
        /// </summary>
        public void ShowAllClubs()
        {
            ViewState.SelectedCity = null;
            ViewState.SelectedClubId = null;
            ViewState.FocusClubId = null;
            ViewState.CameraRequest++;
            RaiseViewStateChanged();
        }

        public void OpenResults() => SetPanel(ClubsMapPanel.Results);

        public void CollapsePanel() => SetPanel(ClubsMapPanel.Collapsed);

        public void ToggleCities() => SetPanel(ViewState.Panel == ClubsMapPanel.Cities ? ClubsMapPanel.Results : ClubsMapPanel.Cities);

        /// <summary>
        /// Shows the found club on the map; a club without a point opens its page.
        /// </summary>
        public void OpenResult(int clubId)
        {
            if (ViewState.Markers.All(marker => marker.Id != clubId))
            {
                OpenClub(clubId);
                return;
            }

            ViewState.Panel = ClubsMapPanel.Collapsed;
            FocusClub(clubId);
        }

        /// <summary>
        /// Sets the text of the search input; the results follow after a short pause.
        /// </summary>
        public async Task SetSearchTextAsync(string? text)
        {
            ViewState.SearchText = text ?? string.Empty;
            RaiseViewStateChanged();

            _searchCts?.Cancel();
            var cts = _searchCts = new CancellationTokenSource();

            try
            {
                await Task.Delay(SearchDebounce, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            ViewState.AppliedSearchText = ViewState.SearchText.Trim();
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Clears the search text; the city is kept.
        /// </summary>
        public void ClearSearch()
        {
            _searchCts?.Cancel();
            _searchCts = null;

            ViewState.SearchText = string.Empty;
            ViewState.AppliedSearchText = string.Empty;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Opens the card of the club of a tapped marker.
        /// </summary>
        public void SelectClub(int clubId)
        {
            ViewState.SelectedClubId = clubId;
            // the club of the query is not focused any more: a new map must not center on it
            ViewState.FocusClubId = null;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Closes the club card.
        /// </summary>
        public void ClearSelection()
        {
            if (ViewState.SelectedClubId is null || ViewState.Clubs.Value is { Count: 1 })
                return;

            ViewState.SelectedClubId = null;
            ViewState.FocusClubId = null;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Asks for the position of the device ("my location"); a denied location is told by a toast.
        /// </summary>
        public async Task LocateAsync()
        {
            await _locationService.RequestAsync();

            // the map gets the final state at once (not debounced): it stops waiting for a position that will not come
            CopyLocation();
            RaiseViewStateChanged();

            if (ViewState.LocationState != DeviceLocationState.Denied)
                return;

            try
            {
                await _notificationsService.ShowAsync(_localizationService.GetString(nameof(Autogenerated.Resources.GO_CLUBS_MAP_LOCATION_DENIED)), GoNotificationType.Warning);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the location denied notification.");
            }
        }

        /// <summary>
        /// Opens the club page.
        /// </summary>
        public void OpenClub(int id) => _navigationService.NavigateTo(NavigationHelper.GetClubRoute(id), NavigationHelper.InAppNavigation);

        /// <summary>
        /// Opens the booking of the club.
        /// </summary>
        public void OpenBooking(int id) => _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(id), NavigationHelper.InAppNavigation);

        public Task OpenRouteAsync(Branch club) => _contactService.OpenRouteAsync(club, ViewState.MapProvider);

        /// <summary>
        /// Closes the open panel, otherwise leaves the screen; an entry opened directly (without an app history) opens Home.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public Task BackAsync(string? historyEntryState)
        {
            if (ViewState.Panel == ClubsMapPanel.Collapsed)
                return _navigationService.GoBackOrNavigateAsync(historyEntryState, NavigationHelper.HomePage);

            CollapsePanel();
            return Task.CompletedTask;
        }

        protected override Task OnInitializing(CancellationToken ct)
        {
            _authService.StateChanged += OnAuthStateChanged;
            _locationService.Changed += OnLocationChanged;
            return base.OnInitializing(ct);
        }

        protected override void OnDisposing(bool isDisposing)
        {
            _authService.StateChanged -= OnAuthStateChanged;
            _locationService.Changed -= OnLocationChanged;
            base.OnDisposing(isDisposing);
        }

        protected override Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            // an unauthenticated user is redirected by the page, the secured calls would only fail
            if (_authService.State != AuthState.Authenticated)
                return Task.CompletedTask;

            return LoadAsync();
        }

        protected override Task OnNavigatedOut(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            CancelLoad();
            _searchCts?.Cancel();
            // a text whose pause was cut off by the navigation is not left pending
            ViewState.AppliedSearchText = ViewState.SearchText.Trim();
            ViewState.Panel = ClubsMapPanel.Collapsed;
            return base.OnNavigatedOut(navigationParameters, cancellationToken);
        }

        private void OnAuthStateChanged(object? sender, AuthState state)
        {
            if (state != AuthState.Unauthenticated)
                return;

            // the data of the previous user is never shown to the next one
            CancelLoad();
            _searchCts?.Cancel();
            ViewState.Clubs.Reset();
            ViewState.SelectedCity = null;
            ViewState.SearchText = string.Empty;
            ViewState.AppliedSearchText = string.Empty;
            ViewState.Panel = ClubsMapPanel.Collapsed;
            ViewState.SelectedClubId = null;
            ViewState.FocusClubId = null;
            _requestedClubId = null;
        }

        private void OnLocationChanged(object? sender, EventArgs e)
        {
            CopyLocation();
            DebounceViewStateChanged();
        }

        private void CopyLocation()
        {
            ViewState.LocationState = _locationService.State;
            ViewState.UserPosition = _locationService.Position;
        }

        private CancellationToken GetLoadToken() => (_loadCts ??= new CancellationTokenSource()).Token;

        private void CancelLoad()
        {
            _loadCts?.Cancel();
            _loadCts = null;
        }

        private async Task LoadAsync()
        {
            CancelLoad();

            _loadCts = new CancellationTokenSource();
            var cancellationToken = _loadCts.Token;

            CopyLocation();
            RaiseViewStateChanged();

            if (!await LoadOptionsAsync(cancellationToken))
                return;

            // the permission prompt belongs to this screen; the position arrives through Changed
            _ = _locationService.RequestAsync();

            await LoadClubsAsync(cancellationToken);
        }

        // false when there is no map to show: the screen opened without a provider (a direct url) leaves for Home
        private async Task<bool> LoadOptionsAsync(CancellationToken cancellationToken)
        {
            try
            {
                // fresh: the operator may switch the map provider while the app runs
                var options = await _mobileOptionsService.RefreshAsync(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return false;

                ViewState.MapProvider = options.MapProvider;
                ViewState.MapApiKey = options.MapApiKey;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot load the map options.");
                ViewState.MapProvider = GoMapProvider.None;
                ViewState.MapApiKey = null;
            }

            if (ViewState.MapProvider != GoMapProvider.None)
                return true;

            _navigationService.NavigateTo(NavigationHelper.HomePage, new NavigationOptions { ReplaceHistoryEntry = true });
            return false;
        }

        private async Task LoadClubsAsync(CancellationToken cancellationToken)
        {
            await ViewState.Clubs.LoadAsync(async ct => (await _branchProvider.GetAsync(ct)).ToList(), Logger, "clubs", DebounceViewStateChanged, cancellationToken);

            if (cancellationToken.IsCancellationRequested || ViewState.Clubs.HasError)
                return;

            // the selected city is kept while a club of it exists, otherwise all cities are shown
            if (ViewState.SelectedCity is { } city && !ViewState.Cities.Contains(city, StringComparer.OrdinalIgnoreCase))
                ViewState.SelectedCity = null;

            ClearSelectionOfHiddenClub();
            ApplyRequestedClub();

            if (ViewState.Clubs.Value is [var onlyClub])
            {
                ViewState.SelectedClubId = onlyClub.Id;
                ViewState.FocusClubId = onlyClub.Id;
            }

            DebounceViewStateChanged();
        }

        // the club of the query is selected and centered once; an unknown club or a club without a point is ignored
        private void ApplyRequestedClub()
        {
            if (_requestedClubId is not { } id || ViewState.Clubs.Value is not { } clubs)
                return;

            var club = clubs.FirstOrDefault(c => c.Id == id);

            if (club is null || !GeoHelper.HasPoint(club))
            {
                _requestedClubId = null;
                return;
            }

            // the club must be visible: all cities are shown when another city is selected
            if (ViewState.SelectedCity is { } city && !string.Equals(club.City?.Trim(), city, StringComparison.OrdinalIgnoreCase))
                ViewState.SelectedCity = null;

            ViewState.SelectedClubId = id;
            ViewState.FocusClubId = id;
            _requestedClubId = null;
        }

        private void SetPanel(ClubsMapPanel panel)
        {
            if (ViewState.Panel == panel)
                return;

            ViewState.Panel = panel;
            RaiseViewStateChanged();
        }

        private void FocusClub(int clubId)
        {
            ViewState.SelectedClubId = clubId;
            ViewState.FocusClubId = clubId;
            ViewState.CameraRequest++;
            RaiseViewStateChanged();
        }

        private void ClearSelectionOfHiddenClub()
        {
            if (ViewState.SelectedClubId is { } id && ViewState.SelectedClub is null)
            {
                ViewState.SelectedClubId = null;

                if (ViewState.FocusClubId == id)
                    ViewState.FocusClubId = null;
            }
        }
    }
}
