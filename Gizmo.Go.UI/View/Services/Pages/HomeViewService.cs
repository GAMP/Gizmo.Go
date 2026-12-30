using Gizmo.Go.Core.Models.Auth;
using Gizmo.Go.Core.Models.Events;
using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.Dialog;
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
    /// Home screen. Every block loads in parallel and fails on its own. A return to the screen refreshes the blocks and keeps
    /// the shown data and the selected city until the new data arrives; a logout clears them.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.HomePage)]
    public sealed class HomeViewService : ViewStateServiceBase<HomeViewState>
    {
        private const int CarouselNewsCount = 5;

        private readonly IAuthService _authService;
        private readonly IAuthOptionsService _authOptionsService;
        private readonly ILadderService _ladderService;
        private readonly IUserBalanceStateService _balanceStateService;
        private readonly IProfilePictureService _profilePictureService;
        private readonly IUserEventsService _userEventsService;
        private readonly IPaymentService _paymentService;
        private readonly IReservationService _reservationService;
        private readonly INewsService _newsService;
        private readonly IBranchProvider _branchProvider;
        private readonly IMobileOptionsService _mobileOptionsService;
        private readonly IDeviceLocationService _locationService;
        private readonly IGizmoGoDialogService _dialogService;
        private readonly NavigationService _navigationService;
        private readonly SemaphoreSlim _newsLoadGate = new(1, 1);

        private CancellationTokenSource? _loadCts;
        private bool _isTopUpSheetOpen;

        public HomeViewService(
            HomeViewState viewState,
            ILogger<HomeViewService> logger,
            IServiceProvider serviceProvider,
            IAuthService authService,
            IAuthOptionsService authOptionsService,
            ILadderService ladderService,
            IUserBalanceStateService balanceStateService,
            IProfilePictureService profilePictureService,
            IUserEventsService userEventsService,
            IPaymentService paymentService,
            IReservationService reservationService,
            INewsService newsService,
            IBranchProvider branchProvider,
            IMobileOptionsService mobileOptionsService,
            IDeviceLocationService locationService,
            IGizmoGoDialogService dialogService,
            NavigationService navigationService) : base(viewState, logger, serviceProvider)
        {
            _authService = authService;
            _authOptionsService = authOptionsService;
            _ladderService = ladderService;
            _balanceStateService = balanceStateService;
            _profilePictureService = profilePictureService;
            _userEventsService = userEventsService;
            _paymentService = paymentService;
            _reservationService = reservationService;
            _newsService = newsService;
            _branchProvider = branchProvider;
            _mobileOptionsService = mobileOptionsService;
            _locationService = locationService;
            _dialogService = dialogService;
            _navigationService = navigationService;
        }

        /// <summary>
        /// Loads the blocks when the screen was opened without a navigation event (the first screen of the app start).
        /// </summary>
        public Task EnsureLoadedAsync() => _loadCts is null ? LoadAsync() : Task.CompletedTask;

        /// <summary>
        /// Opens the city choice; the clubs are filtered on the device, nothing is loaded.
        /// </summary>
        public async Task ChooseCityAsync()
        {
            try
            {
                var dialog = await _dialogService.ShowCitySheetAsync(ViewState.Cities, ViewState.SelectedCity);

                if (dialog.Result != AddComponentResultCode.Opened)
                    return;

                var result = await dialog.WaitForResultAsync();

                // a close without a choice keeps the city
                if (dialog.Result != AddComponentResultCode.Ok || result is null)
                    return;

                ViewState.SelectedCity = result.City;
                RaiseViewStateChanged();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the city sheet.");
            }
        }

        /// <summary>
        /// Reloads the clubs.
        /// </summary>
        public Task ReloadClubsAsync() => LoadClubsAsync(GetLoadToken());

        /// <summary>
        /// Opens the top up sheet; the sheet refreshes the shared balance after a completed top up.
        /// </summary>
        public async Task TopUpAsync()
        {
            // one sheet at a time: a second tap must not open another one
            if (_isTopUpSheetOpen)
                return;

            _isTopUpSheetOpen = true;

            try
            {
                await _dialogService.ShowPaymentDialogAsync(PaymentRequest.TopUp());
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the top up sheet.");
            }
            finally
            {
                _isTopUpSheetOpen = false;
            }
        }

        public void OpenProfile() => _navigationService.NavigateTo(NavigationHelper.ProfileRoute, NavigationHelper.InAppNavigation);

        public void OpenReservations() => _navigationService.NavigateTo(NavigationHelper.ReservationsRoute, NavigationHelper.InAppNavigation);

        public void OpenQrLogin() => _navigationService.NavigateTo(NavigationHelper.QrLoginRoute, NavigationHelper.InAppNavigation);

        public void OpenMap() => _navigationService.NavigateTo(NavigationHelper.ClubsMapRoute, NavigationHelper.InAppNavigation);

        public void OpenNearestReservation()
        {
            if (ViewState.Reservation.Value is not { } reservation)
                return;

            _navigationService.NavigateTo(NavigationHelper.GetNearestReservationRoute(reservation.Id), NavigationHelper.InAppNavigation);
        }

        public void OpenClub(int id) => _navigationService.NavigateTo(NavigationHelper.GetClubRoute(id), NavigationHelper.InAppNavigation);

        /// <summary>
        /// Opens the booking of the club.
        /// </summary>
        public void OpenBooking(int id) => _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(id), NavigationHelper.InAppNavigation);

        /// <summary>
        /// Opens the news sheet on the news; the sheet pages through all the news.
        /// </summary>
        public async Task OpenNewsAsync(int id)
        {
            try
            {
                await _dialogService.ShowNewsSheetAsync(id,
                    ViewState.News.Value?.FirstOrDefault(item => item.Id == id),
                    ct => _newsService.GetListAsync(null, ct));
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the news sheet.");
            }
        }

        /// <summary>
        /// Opens the news of the query. The query is dropped from the url: a reload does not open the news again and the
        /// next notification about the same news does.
        /// </summary>
        public Task OpenRequestedNewsAsync(int id)
        {
            // an unauthenticated user is redirected by the page
            if (_authService.State != AuthState.Authenticated)
                return Task.CompletedTask;

            _navigationService.NavigateTo(NavigationHelper.HomePage,
                new NavigationOptions { ReplaceHistoryEntry = true, HistoryEntryState = NavigationHelper.InAppHistoryState });

            return OpenNewsAsync(id);
        }

        protected override Task OnInitializing(CancellationToken ct)
        {
            _authService.StateChanged += OnAuthStateChanged;
            _userEventsService.EventReceived += OnUserEventReceived;
            _balanceStateService.Changed += OnBalanceChanged;
            _profilePictureService.Changed += OnProfilePictureChanged;
            _locationService.Changed += OnLocationChanged;
            return base.OnInitializing(ct);
        }

        protected override void OnDisposing(bool isDisposing)
        {
            _authService.StateChanged -= OnAuthStateChanged;
            _userEventsService.EventReceived -= OnUserEventReceived;
            _balanceStateService.Changed -= OnBalanceChanged;
            _profilePictureService.Changed -= OnProfilePictureChanged;
            _locationService.Changed -= OnLocationChanged;
            base.OnDisposing(isDisposing);
        }

        protected override Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            // an unauthenticated user is redirected to Welcome by the page, the secured calls would only fail
            if (_authService.State != AuthState.Authenticated)
                return Task.CompletedTask;

            return LoadAsync();
        }

        protected override Task OnNavigatedOut(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            CancelLoad();
            return base.OnNavigatedOut(navigationParameters, cancellationToken);
        }

        private void OnAuthStateChanged(object? sender, AuthState state)
        {
            if (state != AuthState.Unauthenticated)
                return;

            // the data of the previous user is never shown to the next one
            CancelLoad();
            ResetBlocks();
        }

        // the shared balance reloads itself on a balance signal (top ups, usage charges): the screen only redraws
        private void OnBalanceChanged(object? sender, EventArgs e) => DebounceViewStateChanged();

        private void OnProfilePictureChanged(object? sender, EventArgs e) => DebounceViewStateChanged();

        private void OnLocationChanged(object? sender, EventArgs e)
        {
            ViewState.UserPosition = _locationService.Position;
            DebounceViewStateChanged();
        }

        // the news block follows the user events while the screen is open; the old value stays on screen until the new one arrives
        private void OnUserEventReceived(object? sender, UserEvent userEvent)
        {
            if (userEvent is NewsChangedEvent && _loadCts is { } loadCts)
                _ = LoadNewsAsync(loadCts.Token);
        }

        private CancellationToken GetLoadToken() => (_loadCts ??= new CancellationTokenSource()).Token;

        private void CancelLoad()
        {
            _loadCts?.Cancel();
            _loadCts = null;
        }

        private void ResetBlocks()
        {
            ViewState.Logo.Reset();
            ViewState.Level.Reset();
            ViewState.Reservation.Reset();
            ViewState.PaymentOptions.Reset();
            ViewState.News.Reset();
            ViewState.Clubs.Reset();
            ViewState.SelectedCity = null;
        }

        private async Task LoadAsync()
        {
            CancelLoad();

            _loadCts = new CancellationTokenSource();
            var cancellationToken = _loadCts.Token;

            // the position the map screen already read (nothing is asked here)
            ViewState.UserPosition = _locationService.Position;
            RaiseViewStateChanged();

            await Task.WhenAll(
                ViewState.Logo.LoadAsync(async ct => (await _authOptionsService.GetAsync(ct))?.LogoUrl, Logger, "logo", DebounceViewStateChanged, cancellationToken),
                ViewState.Level.LoadAsync(ct => _ladderService.GetLevelAsync(ct), Logger, "ladder level", DebounceViewStateChanged, cancellationToken),
                _balanceStateService.RefreshAsync(),
                ViewState.Reservation.LoadAsync(async ct => (await _reservationService.GetCurrentAsync(ct)).FirstOrDefault(), Logger, "nearest reservation", DebounceViewStateChanged, cancellationToken),
                LoadNewsAsync(cancellationToken),
                ViewState.PaymentOptions.LoadAsync(ct => _paymentService.GetOptionsAsync(ct)!, Logger, "top up options", DebounceViewStateChanged, cancellationToken),
                LoadClubsAsync(cancellationToken),
                LoadMapAvailabilityAsync(cancellationToken),
                _locationService.RefreshIfGrantedAsync());

            if (!cancellationToken.IsCancellationRequested)
                RaiseViewStateChanged();
        }

        private async Task LoadNewsAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _newsLoadGate.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await ViewState.News.LoadAsync(ct => _newsService.GetListAsync(CarouselNewsCount, ct)!,
                    Logger, "news", DebounceViewStateChanged, cancellationToken);
            }
            finally
            {
                _newsLoadGate.Release();
            }
        }

        // the options are cached by the provider; a failure hides the map action
        private async Task LoadMapAvailabilityAsync(CancellationToken cancellationToken)
        {
            try
            {
                // fresh: the operator may switch the map provider while the app runs
                var options = await _mobileOptionsService.RefreshAsync(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return;

                ViewState.IsMapAvailable = options.MapProvider != GoMapProvider.None;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot load the map options.");
                ViewState.IsMapAvailable = false;
            }

            ViewState.IsMapAvailabilityKnown = true;
            DebounceViewStateChanged();
        }

        private async Task LoadClubsAsync(CancellationToken cancellationToken)
        {
            await ViewState.Clubs.LoadAsync(async ct => (await _branchProvider.GetAsync(ct)).ToList(), Logger, "clubs", DebounceViewStateChanged, cancellationToken);

            if (cancellationToken.IsCancellationRequested || ViewState.Clubs.HasError)
                return;

            // the selected city is kept while a club of it exists, otherwise all cities are shown
            if (ViewState.SelectedCity is { } city && !ViewState.Cities.Contains(city, StringComparer.OrdinalIgnoreCase))
            {
                ViewState.SelectedCity = null;
                DebounceViewStateChanged();
            }
        }
    }
}
