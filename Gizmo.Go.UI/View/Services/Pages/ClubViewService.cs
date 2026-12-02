using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services.Pages
{
    /// <summary>
    /// Club page. The route has a parameter (<see cref="NavigationHelper.ClubRoute"/>), which the navigation events of
    /// the view services do not match, so the page starts the load with the id from the route.
    /// </summary>
    [Register()]
    public sealed class ClubViewService : ViewStateServiceBase<ClubViewState>
    {
        private readonly IBranchProvider _branchProvider;
        private readonly IUserAgreementsService _userAgreementsService;
        private readonly IBookingService _bookingService;
        private readonly IMobileOptionsService _mobileOptionsService;
        private readonly IExternalLauncher _externalLauncher;
        private readonly IGizmoGoDialogService _dialogService;
        private readonly ILocalizationService _localizationService;
        private readonly NavigationService _navigationService;

        private CancellationTokenSource? _loadCts;
        private bool _isLoadingAgreements;

        public ClubViewService(
            ClubViewState viewState,
            ILogger<ClubViewService> logger,
            IServiceProvider serviceProvider,
            IBranchProvider branchProvider,
            IUserAgreementsService userAgreementsService,
            IBookingService bookingService,
            IMobileOptionsService mobileOptionsService,
            IExternalLauncher externalLauncher,
            IGizmoGoDialogService dialogService,
            ILocalizationService localizationService,
            NavigationService navigationService) : base(viewState, logger, serviceProvider)
        {
            _branchProvider = branchProvider;
            _userAgreementsService = userAgreementsService;
            _bookingService = bookingService;
            _mobileOptionsService = mobileOptionsService;
            _externalLauncher = externalLauncher;
            _dialogService = dialogService;
            _localizationService = localizationService;
            _navigationService = navigationService;
        }

        public async Task LoadAsync(int id)
        {
            CancelLoad();

            var cts = _loadCts = new CancellationTokenSource();
            ViewState.Details.Reset();
            ViewState.Agreements.Reset();
            ViewState.IsClubRulesExpanded = false;
            ViewState.IsNotFound = false;
            ViewState.IsScheduleExpanded = false;
            RaiseViewStateChanged();

            await Task.WhenAll(
                ViewState.Details.LoadAsync(ct => _branchProvider.GetDetailsAsync(id, ct), Logger, "club details", RaiseViewStateChanged, cts.Token),
                LoadMapOptionsAsync(cts.Token));

            if (cts.IsCancellationRequested)
                return;

            ViewState.IsNotFound = !ViewState.Details.HasError && ViewState.Details.Value is null;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Cancels the running load (the page is left).
        /// </summary>
        public void CancelLoad()
        {
            _loadCts?.Cancel();
            _loadCts = null;
            _isLoadingAgreements = false;
        }

        public void ToggleSchedule()
        {
            ViewState.IsScheduleExpanded = !ViewState.IsScheduleExpanded;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Opens the system dialer with the club phone.
        /// </summary>
        public async Task CallAsync()
        {
            if (ViewState.Details.Value?.Branch.Phone is not { Length: > 0 } phone)
                return;

            try
            {
                await _externalLauncher.OpenAsync("tel:" + string.Concat(phone.Where(c => !char.IsWhiteSpace(c))));
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot open the dialer.");
            }
        }

        /// <summary>
        /// Opens the booking of this club.
        /// </summary>
        public void OpenBooking()
        {
            if (ViewState.Details.Value?.Branch.Id is { } id)
                _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(id), NavigationHelper.InAppNavigation);
        }

        /// <summary>
        /// Opens the map screen with this club selected.
        /// </summary>
        public void OpenOnMap()
        {
            if (ViewState.Details.Value?.Branch.Id is { } id)
                _navigationService.NavigateTo(NavigationHelper.GetClubsMapRoute(id), NavigationHelper.InAppNavigation);
        }

        public Task ToggleClubRulesAsync()
        {
            ViewState.IsClubRulesExpanded = !ViewState.IsClubRulesExpanded;
            RaiseViewStateChanged();
            return ViewState.IsClubRulesExpanded && ViewState.Agreements.Value is null
                ? LoadClubRulesAsync()
                : Task.CompletedTask;
        }

        public async Task LoadClubRulesAsync()
        {
            if (_loadCts is not { } cts || _isLoadingAgreements)
                return;

            _isLoadingAgreements = true;
            try
            {
                await ViewState.Agreements.LoadAsync(ct => _userAgreementsService.GetAsync(ct)!,
                    Logger, "club agreements", RaiseViewStateChanged, cts.Token);
            }
            finally
            {
                if (_loadCts == cts)
                    _isLoadingAgreements = false;
            }
        }

        public void OpenPolicy(int id) =>
            _navigationService.NavigateTo(NavigationHelper.GetProfilePolicyRoute(id), NavigationHelper.InAppNavigation);

        /// <summary>
        /// Returns to the previous screen; an entry opened directly (without an app history) opens Home.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public Task BackAsync(string? historyEntryState) => _navigationService.GoBackOrNavigateAsync(historyEntryState, NavigationHelper.HomePage);

        // a failure keeps the provider None: the page shows the placeholder instead of the map
        private async Task LoadMapOptionsAsync(CancellationToken cancellationToken)
        {
            try
            {
                // fresh: the operator may switch the map provider while the app runs
                var options = await _mobileOptionsService.RefreshAsync(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return;

                ViewState.MapProvider = options.MapProvider;
                ViewState.MapApiKey = options.MapApiKey;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot load the map options.");
            }

            RaiseViewStateChanged();
        }

        public async Task ShowBookingRulesAsync()
        {
            try
            {
                await _dialogService.ShowRulesDialogAsync(
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_CLUB_RULES_BOOKING)),
                    _bookingService.GetOptionsAsync, _loadCts?.Token ?? default);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the rules dialog.");
            }
        }
    }
}
