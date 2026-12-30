using System.Globalization;
using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.UI.Services.Common;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Gizmo.Go.UI.Components.Map
{
    /// <summary>
    /// Club map over the provider map script (<c>src/js/map.js</c>). The full mode has the controls and the gestures, the
    /// preview has neither. A load failure shows a block with "Retry" inside the component.
    /// </summary>
    public partial class ClubMap : ComponentBase, IDisposable
    {
        private const int ClubZoom = 15;
        private const int UserZoom = 14;
        private const int NoPointZoom = 2;

        private ElementReference _canvas;
        private DotNetObjectReference<ClubMap>? _selfReference;
        private int? _mapId;
        private bool _isDisposed;
        private bool _isStarting;
        private bool _isFailed;
        private bool _isLocatePending;

        // what the map shows now: only the changed part is sent on a parameter change
        private IReadOnlyList<ClubMapMarker>? _appliedMarkers;
        private IReadOnlyList<ClubMapCity>? _appliedCities;
        private int? _appliedSelectedId;
        private DevicePosition? _appliedUserPosition;
        private int? _appliedFocusClubId;
        private int _appliedCameraRequest;

        [Inject]
        private IJSRuntime JSRuntime { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        /// <summary>
        /// Gets or sets the map provider; the map is not started for <see cref="GoMapProvider.None"/>.
        /// </summary>
        [Parameter, EditorRequired]
        public GoMapProvider Provider { get; set; }

        [Parameter, EditorRequired]
        public string? ApiKey { get; set; }

        /// <summary>
        /// Gets or sets whether the map is a preview: no controls, no gestures.
        /// </summary>
        [Parameter]
        public bool IsPreview { get; set; }

        /// <summary>
        /// Gets or sets the club points; clubs without a point are not passed.
        /// </summary>
        [Parameter]
        public IReadOnlyList<ClubMapMarker> Markers { get; set; } = [];

        /// <summary>
        /// Gets or sets the city points shown instead of the clubs on a distant zoom; empty keeps the clubs on every zoom.
        /// </summary>
        [Parameter]
        public IReadOnlyList<ClubMapCity> Cities { get; set; } = [];

        [Parameter]
        public int? SelectedClubId { get; set; }

        [Parameter]
        public DevicePosition? UserPosition { get; set; }

        /// <summary>
        /// Gets or sets whether the device location was denied (the "my location" button shows it).
        /// </summary>
        [Parameter]
        public bool LocationDenied { get; set; }

        /// <summary>
        /// Gets or sets the club the camera centers on once instead of fitting all the markers.
        /// </summary>
        [Parameter]
        public int? FocusClubId { get; set; }

        /// <summary>
        /// Gets or sets a number that moves the camera again when it changes: to the focused club or to all the markers.
        /// </summary>
        [Parameter]
        public int CameraRequest { get; set; }

        /// <summary>
        /// Gets or sets the content under the controls at the bottom of the full map.
        /// </summary>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public EventCallback<int> OnMarkerClick { get; set; }

        [Parameter]
        public EventCallback<ClubMapCity> OnCityClick { get; set; }

        [Parameter]
        public EventCallback OnMapClick { get; set; }

        /// <summary>
        /// Raised when "my location" is tapped: the caller asks for the position.
        /// </summary>
        [Parameter]
        public EventCallback OnLocate { get; set; }

        [Parameter]
        public EventCallback OnLoadFailed { get; set; }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (_isDisposed || Provider == GoMapProvider.None)
                return;

            if (firstRender)
                await StartAsync();
            else if (_mapId is not null)
                await SyncAsync();
        }

        [JSInvokable("OnMarkerClick")]
        public Task OnJsMarkerClick(int clubId) => OnMarkerClick.InvokeAsync(clubId);

        [JSInvokable("OnCityClick")]
        public Task OnJsCityClick(int index) =>
            _appliedCities?.ElementAtOrDefault(index) is { } city ? OnCityClick.InvokeAsync(city) : Task.CompletedTask;

        [JSInvokable("OnMapClick")]
        public Task OnJsMapClick() => OnMapClick.InvokeAsync();

        [JSInvokable("OnLoadFailed")]
        public async Task OnJsLoadFailed()
        {
            if (_isDisposed || _isFailed)
                return;

            _isFailed = true;
            await InvokeAsync(StateHasChanged);
            await OnLoadFailed.InvokeAsync();
        }

        public void Dispose()
        {
            _isDisposed = true;

            if (_mapId is { } id)
                _ = DisposeMapAsync(id);

            _selfReference?.Dispose();
        }

        private async Task StartAsync()
        {
            if (_isStarting)
                return;

            _isStarting = true;

            try
            {
                var provider = Provider == GoMapProvider.Google ? "google" : "yandex";
                var result = await JSRuntime.InvokeAsync<string>("gizmoGoMap.load", provider, ApiKey ?? string.Empty, GetMapLanguage(Provider));

                if (_isDisposed)
                    return;

                // the operator changed the key of a provider whose script this page has loaded: only a reload loads the new one
                if (result == "reload")
                {
                    NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);
                    return;
                }

                if (result != "ok")
                {
                    await FailAsync();
                    return;
                }

                _selfReference ??= DotNetObjectReference.Create(this);

                var (lat, lon, zoom) = GetInitialView();
                var id = await JSRuntime.InvokeAsync<int>(
                    "gizmoGoMap.create",
                    _canvas,
                    new { provider, mode = IsPreview ? "preview" : "full", center = new { lat, lon }, zoom },
                    _selfReference);

                if (_isDisposed)
                {
                    await DisposeMapAsync(id);
                    return;
                }

                _mapId = id;
                await SyncAsync();
            }
            catch (JSException)
            {
                if (!_isDisposed)
                    await FailAsync();
            }
            finally
            {
                _isStarting = false;
            }
        }

        private async Task FailAsync()
        {
            if (_isFailed)
                return;

            _isFailed = true;
            StateHasChanged();
            await OnLoadFailed.InvokeAsync();
        }

        private async Task RetryAsync()
        {
            if (_mapId is { } id)
            {
                _mapId = null;
                await DisposeMapAsync(id);
            }

            _appliedMarkers = null;
            _appliedCities = null;
            _appliedSelectedId = null;
            _appliedUserPosition = null;
            _appliedFocusClubId = null;
            _isFailed = false;
            StateHasChanged();

            await StartAsync();
        }

        // applies only what changed since the last call
        private async Task SyncAsync()
        {
            if (_mapId is not { } id)
                return;

            try
            {
                var markersChanged = _appliedMarkers is null || !_appliedMarkers.SequenceEqual(Markers);

                // the camera follows only other clubs or points, not an open state that changed with the clock
                var pointsChanged = _appliedMarkers is null
                    || !_appliedMarkers.Select(GetPoint).SequenceEqual(Markers.Select(GetPoint));

                if (markersChanged)
                {
                    var payload = Markers.Select(marker => new
                    {
                        id = marker.Id,
                        lat = marker.Latitude,
                        lon = marker.Longitude,
                        name = marker.Name,
                        address = marker.Address,
                        stateText = marker.IsOpen is { } isOpen
                            ? LocalizationService.GetString(isOpen
                                ? nameof(Autogenerated.Resources.GO_HOME_CLUB_OPEN)
                                : nameof(Autogenerated.Resources.GO_HOME_CLUB_CLOSED))
                            : null,
                        isOpen = marker.IsOpen,
                    }).ToList();

                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.setMarkers", id, payload);
                    _appliedMarkers = Markers;
                }

                if (_appliedCities is null || !_appliedCities.SequenceEqual(Cities))
                {
                    var payload = Cities.Select(city => new { lat = city.Latitude, lon = city.Longitude, name = city.Label, count = city.Count }).ToList();

                    // before the call: a tap on a new point must find its city
                    _appliedCities = Cities;
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.setCities", id, payload);
                }

                if (_appliedSelectedId != SelectedClubId || markersChanged)
                {
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.select", id, SelectedClubId);
                    _appliedSelectedId = SelectedClubId;
                }

                if (_appliedUserPosition != UserPosition)
                {
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.setUser", id, UserPosition?.Latitude, UserPosition?.Longitude);
                    _appliedUserPosition = UserPosition;

                    // the position arrived after the "my location" tap
                    if (_isLocatePending && UserPosition is not null)
                    {
                        _isLocatePending = false;
                        await JSRuntime.InvokeVoidAsync("gizmoGoMap.centerOn", id, UserPosition.Latitude, UserPosition.Longitude, UserZoom);
                    }
                }

                var focus = FocusClubId is { } focusId ? Markers.FirstOrDefault(marker => marker.Id == focusId) : null;

                var isCameraRequested = _appliedCameraRequest != CameraRequest;
                _appliedCameraRequest = CameraRequest;

                // a cleared focus can be requested again later
                if (FocusClubId is null || isCameraRequested)
                    _appliedFocusClubId = null;

                if (focus is not null && _appliedFocusClubId != FocusClubId)
                {
                    _appliedFocusClubId = FocusClubId;
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.centerOn", id, focus.Latitude, focus.Longitude, ClubZoom);
                }
                else if ((pointsChanged || isCameraRequested) && focus is null)
                {
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.fit", id);
                }
            }
            catch (JSException)
            {
                if (!_isDisposed)
                    await FailAsync();
            }
        }

        protected override void OnParametersSet()
        {
            // a denied location never brings a position: "my location" stops waiting for it
            if (LocationDenied)
                _isLocatePending = false;

            base.OnParametersSet();
        }

        private async Task LocateAsync()
        {
            if (UserPosition is { } position && _mapId is { } id)
            {
                try
                {
                    await JSRuntime.InvokeVoidAsync("gizmoGoMap.centerOn", id, position.Latitude, position.Longitude, UserZoom);
                }
                catch (JSException)
                {
                    await FailAsync();
                    return;
                }
            }
            else
            {
                _isLocatePending = true;
            }

            await OnLocate.InvokeAsync();
        }

        private async Task ZoomAsync(int delta)
        {
            if (_mapId is not { } id)
                return;

            try
            {
                await JSRuntime.InvokeVoidAsync("gizmoGoMap.zoomBy", id, delta);
            }
            catch (JSException)
            {
                await FailAsync();
            }
        }

        private async Task DisposeMapAsync(int id)
        {
            try
            {
                await JSRuntime.InvokeVoidAsync("gizmoGoMap.dispose", id);
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
            {
            }
        }

        private static (int Id, decimal Latitude, decimal Longitude) GetPoint(ClubMapMarker marker) =>
            (marker.Id, marker.Latitude, marker.Longitude);

        // the focused club, otherwise the first club of the list, otherwise the position of the device, otherwise the world
        private (double Lat, double Lon, int Zoom) GetInitialView()
        {
            var club = FocusClubId is { } focusId
                ? Markers.FirstOrDefault(marker => marker.Id == focusId) ?? Markers.FirstOrDefault()
                : Markers.FirstOrDefault();

            if (club is not null)
                return ((double)club.Latitude, (double)club.Longitude, ClubZoom);

            if (UserPosition is { } position)
                return (position.Latitude, position.Longitude, UserZoom);

            return (0, 0, NoPointZoom);
        }

        // the language of the provider script: Yandex v3 takes one of its locales (en_US for the languages it has not),
        // Google takes the language code of the app culture ("pt" is Portuguese (Brazil) for Google)
        private static string GetMapLanguage(GoMapProvider provider)
        {
            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

            if (provider == GoMapProvider.Google)
                return language == CultureInfo.InvariantCulture.TwoLetterISOLanguageName ? "en" : language;

            return language switch
            {
                "ru" => "ru_RU",
                "tr" => "tr_TR",
                _ => "en_US",
            };
        }
    }
}
