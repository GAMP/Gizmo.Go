using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Notification;
using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Models.Settings;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Core.Services.Notification;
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
    /// Booking of PCs in a club: rules, session, PC selection and order on one page (<see cref="NavigationHelper.BookingRoute"/>).
    /// The route has a parameter, which the navigation events of the view services do not match, so the page starts the
    /// load with the id from the route and applies the step of the query.
    /// </summary>
    [Register()]
    public sealed class BookingViewService : ViewStateServiceBase<BookingViewState>
    {
        private const int GroupColorCount = 6;
        private const int OtherTabColumns = 6;

        private readonly IBookingService _bookingService;
        private readonly IBranchProvider _branchProvider;
        private readonly IUserAgreementsService _userAgreementsService;
        private readonly IBookingRulesService _bookingRulesService;
        private readonly IUserBalanceStateService _balanceStateService;
        private readonly IPaymentService _paymentService;
        private readonly IExternalLauncher _externalLauncher;
        private readonly IGizmoGoNotificationsService _notificationsService;
        private readonly IGizmoGoDialogService _dialogService;
        private readonly ILocalizationService _localizationService;
        private readonly NavigationService _navigationService;
        private readonly JSRuntimeService _jsRuntimeService;

        private CancellationTokenSource? _loadCts;
        private int _clubId;
        private string? _historyEntryState;
        private BookingRulesAcceptance _currentRules = new();
        private BookingRulesAcceptance _acceptedRules = new();
        private bool _isClubRulesShown;

        public BookingViewService(
            BookingViewState viewState,
            ILogger<BookingViewService> logger,
            IServiceProvider serviceProvider,
            IBookingService bookingService,
            IBranchProvider branchProvider,
            IUserAgreementsService userAgreementsService,
            IBookingRulesService bookingRulesService,
            IUserBalanceStateService balanceStateService,
            IPaymentService paymentService,
            IExternalLauncher externalLauncher,
            IGizmoGoNotificationsService notificationsService,
            IGizmoGoDialogService dialogService,
            ILocalizationService localizationService,
            NavigationService navigationService,
            JSRuntimeService jsRuntimeService) : base(viewState, logger, serviceProvider)
        {
            _jsRuntimeService = jsRuntimeService;
            _bookingService = bookingService;
            _branchProvider = branchProvider;
            _userAgreementsService = userAgreementsService;
            _bookingRulesService = bookingRulesService;
            _balanceStateService = balanceStateService;
            _paymentService = paymentService;
            _externalLauncher = externalLauncher;
            _notificationsService = notificationsService;
            _dialogService = dialogService;
            _localizationService = localizationService;
            _navigationService = navigationService;
        }

        protected override Task OnInitializing(CancellationToken ct)
        {
            _balanceStateService.Changed += OnBalanceChanged;
            return base.OnInitializing(ct);
        }

        protected override void OnDisposing(bool isDisposing)
        {
            _balanceStateService.Changed -= OnBalanceChanged;
            base.OnDisposing(isDisposing);
        }

        private Branch? Club => ViewState.Club.Value?.Branch;

        private CancellationToken Token => (_loadCts ??= new CancellationTokenSource()).Token;

        /// <summary>
        /// Starts the booking of a club: clears the flow and loads the club, its rules and the reservation options.
        /// </summary>
        public async Task LoadAsync(int id)
        {
            CancelLoad();

            var cts = _loadCts = new CancellationTokenSource();
            _clubId = id;
            ViewState.Reset();
            RaiseViewStateChanged();

            await Task.WhenAll(
                ViewState.Club.LoadAsync(ct => _branchProvider.GetDetailsAsync(id, ct), Logger, "booking club", RaiseViewStateChanged, cts.Token),
                ViewState.Options.LoadAsync(ct => _bookingService.GetOptionsAsync(ct)!, Logger, "booking options", RaiseViewStateChanged, cts.Token),
                ViewState.Agreements.LoadAsync(ct => _userAgreementsService.GetAsync(ct)!, Logger, "booking club rules", RaiseViewStateChanged, cts.Token));

            if (cts.IsCancellationRequested)
                return;

            ViewState.IsNotFound = !ViewState.Club.HasError && ViewState.Club.Value is null;

            if (Club is { } club && ViewState.Options.Value is { } options && ViewState.Agreements.Value is { } agreements)
            {
                Initialize(club, options);
                await InitializeRulesAsync(agreements, options);

                if (cts.IsCancellationRequested)
                    return;

                ViewState.IsReady = true;
            }

            RaiseViewStateChanged();
        }

        /// <summary>
        /// Cancels the running requests (the page is left).
        /// </summary>
        public void CancelLoad()
        {
            _loadCts?.Cancel();
            _loadCts = null;
        }

        /// <summary>
        /// Shows the step of the query. A step whose data is missing goes back through the history when the entry was
        /// opened inside the flow (each forward step adds one entry after the previous step), otherwise (a reload of a
        /// direct entry, a link) it is replaced by step 1.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public async Task ApplyStepAsync(int id, int step, string? historyEntryState)
        {
            _historyEntryState = historyEntryState;

            if (step is < 1 or > 3)
                step = 1;

            var isAvailable = step switch
            {
                2 => ViewState.HasSession && ViewState.HasAvailability,
                3 => ViewState.Offer is not null,
                _ => true
            };

            if (!isAvailable)
            {
                if (NavigationHelper.IsInAppEntry(historyEntryState))
                {
                    await _navigationService.GoBackAsync();
                    return;
                }

                step = 1;
                _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(id), new NavigationOptions { ReplaceHistoryEntry = true });
                historyEntryState = null;
            }

            // the screen before the flow is known only for a step 1 opened inside the app (from the club page)
            if (step == 1)
                ViewState.IsFlowStartedInApp = NavigationHelper.IsInAppEntry(historyEntryState);

            if (ViewState.Step == step)
                return;

            ViewState.Step = step;
            ViewState.TopUpStage = BookingTopUpStage.None;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Returns to the previous step (the club page from step 1); a direct entry replaces itself with the previous screen.
        /// The rules are no history entries: the booking rules return to the club rules when both were shown.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public Task BackAsync(string? historyEntryState)
        {
            if (ViewState.Step == 1 && ViewState.RulesStep == BookingRulesStep.Booking && _isClubRulesShown)
            {
                ViewState.RulesStep = BookingRulesStep.Club;
                RaiseViewStateChanged();
                return Task.CompletedTask;
            }

            var fallback = ViewState.Step <= 1
                ? NavigationHelper.GetClubRoute(_clubId)
                : NavigationHelper.GetBookingRoute(_clubId, ViewState.Step - 1);

            return _navigationService.GoBackOrNavigateAsync(historyEntryState, fallback);
        }

        /// <summary>
        /// Accepts the shown rules and opens the next screen. The acceptance is kept on the device.
        /// </summary>
        public async Task AcceptRulesAsync()
        {
            if (ViewState.RulesStep == BookingRulesStep.None)
                return;

            var isClub = ViewState.RulesStep == BookingRulesStep.Club;

            _acceptedRules = new BookingRulesAcceptance
            {
                ClubRules = isClub ? _currentRules.ClubRules : _acceptedRules.ClubRules,
                BookingRules = isClub ? _acceptedRules.BookingRules : _currentRules.BookingRules
            };

            ViewState.RulesStep = isClub ? GetBookingRulesStep() : BookingRulesStep.None;
            RaiseViewStateChanged();

            try
            {
                await _bookingRulesService.AcceptAsync(_clubId, _acceptedRules);
            }
            catch (Exception ex)
            {
                // the rules are shown again at the next booking
                Logger.LogError(ex, "Cannot store the accepted booking rules.");
            }
        }

        /// <summary>
        /// Repeats the action of the current step that failed.
        /// </summary>
        public Task RetryAsync() => ViewState.Step switch
        {
            1 => SelectHostsAsync(),
            2 => ContinueAsync(),
            _ => BookAsync()
        };

        // the session and the selection do not change while a step action runs: its result belongs to the current values
        public void SelectDate(DateOnly date)
        {
            if (ViewState.IsBusy || ViewState.Date == date)
                return;

            ViewState.Date = date;

            // the chosen time may be in the past on another day (today)
            if (Club is { } club)
                RefreshTimeChoice(club);

            SessionChanged();
        }

        /// <summary>
        /// Selects the hour of the start; the minutes stay when the hour has them.
        /// </summary>
        public void SelectHour(int hour)
        {
            var slots = ViewState.Slots.Where(slot => slot.Hour == hour).ToList();

            if (slots.Count == 0)
                return;

            // the minutes stay when the new hour has them
            var sameMinutes = new TimeOnly(hour, ViewState.StartTime?.Minute ?? 0);
            SelectStartTime(slots.Contains(sameMinutes) ? sameMinutes : slots[0]);
        }

        public void SelectStartTime(TimeOnly time)
        {
            if (ViewState.IsBusy || ViewState.StartTime == time || !ViewState.Slots.Contains(time))
                return;

            ViewState.StartTime = time;
            SessionChanged();
        }

        public void SelectDuration(int minutes)
        {
            if (ViewState.IsBusy || ViewState.Duration == minutes)
                return;

            ViewState.Duration = minutes;
            SessionChanged();
        }

        /// <summary>
        /// Loads the halls, availability and prices of the session and opens the PC selection; without a free PC the
        /// "no options" dialog is shown.
        /// </summary>
        public async Task SelectHostsAsync()
        {
            if (ViewState.IsBusy || !ViewState.HasSession)
                return;

            if (IsStartPassed())
            {
                await HandleTimePassedAsync();
                return;
            }

            var token = Token;
            ViewState.IsBusy = true;
            ViewState.HasActionError = false;
            RaiseViewStateChanged();

            var hasFreeHosts = false;

            try
            {
                if (!await LoadSelectionDataAsync(token))
                {
                    ViewState.IsNotFound = true;
                    return;
                }

                hasFreeHosts = ViewState.FreeHostIds.Count > 0;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot load the booking availability.");
                ViewState.HasActionError = true;
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            if (ViewState.HasActionError || ViewState.IsNotFound)
                return;

            if (!hasFreeHosts)
            {
                await ShowNoOptionsAsync();
                return;
            }

            _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(_clubId, 2), NavigationHelper.InAppNavigation);
        }

        public void SelectTab(int key)
        {
            ViewState.SelectedTabKey = key;
            ViewState.Zoom = GetFitZoom();
            RaiseViewStateChanged();
        }

        public void SetMapView(bool isMap)
        {
            ViewState.IsMapView = isMap;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Adds the host group to the filter or removes it; the hidden hosts stay selected.
        /// </summary>
        public void ToggleGroup(int groupId)
        {
            var groups = ViewState.GroupFilter.ToHashSet();

            if (!groups.Remove(groupId))
                groups.Add(groupId);

            ViewState.GroupFilter = groups;
            RaiseViewStateChanged();
        }

        public void ZoomIn() => SetZoom(ViewState.Zoom + MapZoom.Step);

        public void ZoomOut() => SetZoom(ViewState.Zoom - MapZoom.Step);

        /// <summary>
        /// Fits the map of the selected tab to the screen width.
        /// </summary>
        public void ZoomFit() => SetZoom(GetFitZoom());

        public void ToggleHost(int hostId)
        {
            if (ViewState.IsBusy || !ViewState.FreeHostIds.Contains(hostId))
                return;

            var selected = ViewState.SelectedHostIds.ToList();

            if (!selected.Remove(hostId))
            {
                // one host per reservation: the new host replaces the previous one
                if (ViewState.Options.Value?.MultiHostDisable == true)
                    selected.Clear();

                selected.Add(hostId);
            }

            ViewState.SelectedHostIds = selected;
            ViewState.Offer = null;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Creates the offer for the selected hosts and opens the order. A host that is no longer free or has no
        /// price shows the "host already taken" sheet.
        /// </summary>
        public async Task ContinueAsync()
        {
            if (ViewState.IsBusy || ViewState.SelectedHostIds.Count == 0 || !TryGetStartUtc(out var startUtc))
                return;

            if (IsStartPassed())
            {
                await HandleTimePassedAsync();
                return;
            }

            var token = Token;
            ViewState.IsBusy = true;
            ViewState.HasActionError = false;
            RaiseViewStateChanged();

            BookingOfferResult? result = null;

            try
            {
                result = await _bookingService.CreateOfferAsync(_clubId, startUtc, ViewState.Duration!.Value, ViewState.SelectedHostIds, token);

                if (result.Code == BookingOfferResultCode.Success && result.Offer is not null)
                {
                    ViewState.Offer = result.Offer;
                    ViewState.AmountKind = BookingAmountKind.Full;
                    ViewState.ResetPaymentMethod();
                    await Task.WhenAll(_balanceStateService.RefreshAsync(), LoadPaymentOptionsAsync(token));
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot create the booking offer.");
                ViewState.HasActionError = true;
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            if (result is null || ViewState.HasActionError)
                return;

            if (result.Code == BookingOfferResultCode.Success && result.Offer is not null)
                _navigationService.NavigateTo(NavigationHelper.GetBookingRoute(_clubId, 3), NavigationHelper.InAppNavigation);
            else
                await HandleHostsUnavailableAsync(result.UnavailableHostIds);
        }

        public void SelectAmountKind(BookingAmountKind kind)
        {
            if (ViewState.IsBusy)
                return;

            ViewState.AmountKind = kind;

            // an online payment pays only the whole amount: the minimum is paid from the balance
            if (ViewState.PaymentMethod == BookingPaymentMethodKind.Pay && !ViewState.IsFullAmount)
                ViewState.PaymentMethod = BookingPaymentMethodKind.Balance;

            RaiseViewStateChanged();
        }

        public void SelectPaymentMethod(BookingPaymentMethodKind kind)
        {
            if (ViewState.IsBusy || ViewState.PaymentMethod == kind)
                return;

            if (kind == BookingPaymentMethodKind.Pay && (ViewState.PayMethodId is null || !ViewState.IsFullAmount))
                return;

            ViewState.PaymentMethod = kind;
            RaiseViewStateChanged();
        }

        public Task RetryBalanceAsync() => _balanceStateService.RefreshAsync();

        public async Task ShowBookingRulesAsync()
        {
            if (ViewState.Options.Value is not { } options)
                return;

            try
            {
                await _dialogService.ShowRulesDialogAsync(
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_CLUB_RULES_BOOKING)),
                    _ => Task.FromResult(options));
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the booking rules dialog.");
            }
        }

        /// <summary>
        /// Books the offer: pays exactly the chosen amount and creates the reservation. A missing amount of the balance is
        /// topped up first.
        /// </summary>
        public async Task BookAsync()
        {
            if (ViewState.IsBusy || ViewState.Offer is null || !ViewState.CanBook)
                return;

            if (IsStartPassed())
            {
                await HandleTimePassedAsync();
                return;
            }

            if (ViewState.IsTopUpNeeded)
            {
                var token = Token;
                var outcome = await TopUpMissingAsync();

                if (token.IsCancellationRequested)
                    return;

                if (outcome == PaymentDialogOutcome.Home)
                {
                    // the top up goes on without the booking
                    await FinishFlowAsync();
                    await NotifyAsync(nameof(Autogenerated.Resources.GO_BOOKING_TOPUP_LEFT));
                    return;
                }

                if (outcome == PaymentDialogOutcome.Failed)
                    await CheckHostsAsync();

                if (outcome != PaymentDialogOutcome.Completed)
                    return;

                // the payment takes a while
                if (IsStartPassed())
                {
                    SetTopUpStage(BookingTopUpStage.None);
                    await HandleTimePassedAsync();
                    return;
                }

                // the new balance is unknown or still not enough
                if (ViewState.Balance.Value is null || ViewState.MissingAmount > 0)
                {
                    SetTopUpStage(BookingTopUpStage.Refused);
                    return;
                }
            }

            await BookOfferAsync();
        }

        /// <summary>
        /// Shows the order again after the booking was refused.
        /// </summary>
        public void ReturnToOrder()
        {
            ViewState.HasActionError = false;
            SetTopUpStage(BookingTopUpStage.None);
        }

        /// <summary>
        /// Leaves the booking for Home. A booking that is being made after a top up is finished by the server.
        /// </summary>
        public Task LeaveAsync()
        {
            // a second tap must not step back once more
            if (_loadCts is null)
                return Task.CompletedTask;

            // the result of the running booking must not finish the flow again
            CancelLoad();
            return FinishFlowAsync();
        }

        // after a refused top up: the hosts are checked before the user pays again
        private async Task CheckHostsAsync()
        {
            if (IsStartPassed())
            {
                await HandleTimePassedAsync();
                return;
            }

            if (ViewState.IsBusy || ViewState.Offer is not { } offer)
                return;

            var token = Token;
            BookingOfferResult? renewed = null;
            ViewState.IsBusy = true;
            RaiseViewStateChanged();

            try
            {
                renewed = await RenewOfferAsync(offer, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // the hosts are checked again by the booking itself
                Logger.LogWarning(ex, "Cannot check the hosts after a refused top up.");
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            if (renewed is { Code: not BookingOfferResultCode.Success })
                await HandleHostsUnavailableAsync(renewed.UnavailableHostIds);
        }

        private void SetTopUpStage(BookingTopUpStage stage)
        {
            ViewState.TopUpStage = stage;
            RaiseViewStateChanged();
        }

        // tops up the missing amount on the payment screen; a completed top up is followed by the "booking is being made" screen
        private async Task<PaymentDialogOutcome> TopUpMissingAsync()
        {
            if (ViewState.TopUpAmount is not { } amount || ViewState.PayMethodId is not { } methodId)
                return PaymentDialogOutcome.Closed;

            ViewState.IsBusy = true;
            ViewState.HasActionError = false;
            RaiseViewStateChanged();

            IDisposable? placeholder = null;
            var outcome = PaymentDialogOutcome.Closed;
            var token = Token;

            try
            {
                // the window for the payment page is opened in the click, so the browser does not block it
                placeholder = await OpenPlaceholderAsync();
                var result = await _dialogService.ShowPaymentDialogAsync(PaymentRequest.TopUpStart(amount, methodId, ViewState.PaymentSession, placeholder));
                placeholder = null;

                outcome = result.Outcome;

                // the payment screen has already refreshed the shared balance
                if (outcome == PaymentDialogOutcome.Completed && !token.IsCancellationRequested)
                {
                    ViewState.ToppedUpAmount = amount;
                    ViewState.TopUpStage = BookingTopUpStage.Confirming;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot top up the balance.");
                await _notificationsService.ShowAsync(_localizationService.GetString(nameof(Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED)), GoNotificationType.Error);
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            await CloseUnusedAsync(placeholder);

            return outcome;
        }

        private async Task BookOfferAsync()
        {
            var isAfterTopUp = ViewState.TopUpStage == BookingTopUpStage.Confirming;

            if (ViewState.IsBusy || ViewState.Offer is not { } offer || ViewState.PaymentAmount is not { } amount || !ViewState.CanBook)
            {
                if (isAfterTopUp)
                    SetTopUpStage(BookingTopUpStage.Refused);

                return;
            }

            var methodId = amount > 0 && ViewState.PaymentMethod == BookingPaymentMethodKind.Pay ? ViewState.PayMethodId : null;

            var token = Token;
            ViewState.IsBusy = true;
            ViewState.HasActionError = false;
            RaiseViewStateChanged();

            // an online payment opens the provider page: the window is opened in the click, so the browser does not block it;
            // the step is busy before that, so a second tap cannot open another window
            var placeholder = methodId is null ? null : await OpenPlaceholderAsync();

            BookingResult? result = null;
            BookingOfferResult? renewed = null;

            try
            {
                // the user who leaves after the top up still gets the booking
                result = await _bookingService.BookAsync(offer.OfferId, amount, methodId, isAfterTopUp ? CancellationToken.None : token);

                if (token.IsCancellationRequested)
                {
                    await CloseUnusedAsync(placeholder);

                    if (isAfterTopUp && result.Code != BookingResultCode.Success)
                        await NotifyAsync(nameof(Autogenerated.Resources.GO_BOOKING_TOPUP_LEFT));

                    return;
                }

                // the offer lives on the server for a limited time: a new one with the same price is booked at once
                if (result.Code == BookingResultCode.OfferExpired && !IsStartPassed())
                {
                    renewed = await RenewOfferAsync(offer, token);

                    if (renewed is { Code: BookingOfferResultCode.Success, Offer: { } next } && next.Total == offer.Total && ViewState.PaymentAmount == amount)
                    {
                        offer = next;
                        result = await _bookingService.BookAsync(offer.OfferId, amount, methodId, token);
                    }
                }

                if (result.Code == BookingResultCode.InsufficientDeposit)
                    await _balanceStateService.RefreshAsync();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await CloseUnusedAsync(placeholder);
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot book the offer.");

                if (token.IsCancellationRequested)
                {
                    await CloseUnusedAsync(placeholder);

                    if (isAfterTopUp)
                        await NotifyAsync(nameof(Autogenerated.Resources.GO_BOOKING_TOPUP_LEFT));

                    return;
                }

                ViewState.HasActionError = true;
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            if (result is null || ViewState.HasActionError)
            {
                if (isAfterTopUp)
                    SetTopUpStage(BookingTopUpStage.Refused);

                await CloseUnusedAsync(placeholder);
                return;
            }

            // the reservation is created with a pending online payment: the payment screen waits for it
            if (result.Code == BookingResultCode.Success && result.Payment is { } payment)
            {
                await PayOnlineAsync(result.ReservationId, amount, payment, placeholder);
                return;
            }

            await CloseUnusedAsync(placeholder);

            // the taken hosts and the passed time have their own sheets over the order
            if (isAfterTopUp && result.Code != BookingResultCode.Success)
            {
                var hasSheet = result.Code == BookingResultCode.HostsUnavailable
                               || (result.Code == BookingResultCode.OfferExpired && (IsStartPassed() || renewed is { Code: not BookingOfferResultCode.Success }));

                SetTopUpStage(hasSheet ? BookingTopUpStage.None : BookingTopUpStage.Refused);
            }

            switch (result.Code)
            {
                case BookingResultCode.Success:
                    await ShowSuccessAsync(result.ReservationId, amount, isPaidOnline: false);
                    break;

                // the reservation exists, its payment did not start: the player pays it in "My reservations"
                case BookingResultCode.PaymentNotStarted:
                    await FinishFlowAsync();
                    OpenReservation(result.ReservationId);
                    await NotifyAsync(nameof(Autogenerated.Resources.GO_BOOKING_PAYMENT_NOT_STARTED));
                    break;

                // the booking is refused: the sheet leads back to the PC selection or to the session, as at step 2
                case BookingResultCode.HostsUnavailable:
                    await HandleHostsUnavailableAsync(result.UnavailableHostIds);
                    break;

                case BookingResultCode.OfferExpired when IsStartPassed():
                    await HandleTimePassedAsync();
                    break;

                // the selection cannot be offered again
                case BookingResultCode.OfferExpired when renewed is { Code: not BookingOfferResultCode.Success }:
                    await HandleHostsUnavailableAsync(renewed.UnavailableHostIds);
                    break;
            }
        }

        private void Initialize(Branch club, BookingOptions options)
        {
            ViewState.Durations = BookingTimeHelper.GetDurations(options);
            ViewState.Duration = BookingTimeHelper.GetDefaultDuration(ViewState.Durations);
            RefreshTimeChoice(club);
        }

        // finds which rules the user has not accepted yet on this device
        private async Task InitializeRulesAsync(IReadOnlyList<UserAgreement> agreements, BookingOptions options)
        {
            _currentRules = _bookingRulesService.GetCurrent(agreements, options);
            _acceptedRules = await _bookingRulesService.GetAcceptedAsync(_clubId);
            _isClubRulesShown = _currentRules.ClubRules is { } clubRules && clubRules != _acceptedRules.ClubRules;

            ViewState.RulesStep = _isClubRulesShown ? BookingRulesStep.Club : GetBookingRulesStep();
        }

        private BookingRulesStep GetBookingRulesStep() =>
            _currentRules.BookingRules == _acceptedRules.BookingRules ? BookingRulesStep.None : BookingRulesStep.Booking;

        // the days and start times that can still be chosen; a start time that is gone is replaced by the nearest one
        private void RefreshTimeChoice(Branch club)
        {
            ViewState.Days = BookingTimeHelper.GetDays(club);

            if (ViewState.Date is not { } date || !ViewState.Days.Contains(date))
                ViewState.Date = ViewState.Days.Cast<DateOnly?>().FirstOrDefault();

            ViewState.Slots = ViewState.Date is { } day ? BookingTimeHelper.GetSlots(club, day) : [];
            ViewState.StartTime = BookingTimeHelper.GetNearestSlot(ViewState.Slots, ViewState.StartTime ?? TimeOnly.MinValue);
        }

        private bool IsStartPassed() => TryGetStartUtc(out var startUtc) && startUtc <= DateTime.UtcNow;

        // the server refuses a session in the past: the user chooses the time and the hosts again
        private async Task HandleTimePassedAsync()
        {
            try
            {
                var dialog = await _dialogService.ShowActionSheetAsync(
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_TIME_PASSED_TITLE)),
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_TIME_PASSED_TEXT)),
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_TIME_PASSED_BUTTON)),
                    hasCancel: false);

                if (dialog.Result == AddComponentResultCode.Opened)
                    await dialog.WaitForResultAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the booking time passed sheet.");
            }

            await ReturnToSessionAsync();
        }

        // clears the selection and opens the session step
        private async Task ReturnToSessionAsync()
        {
            ViewState.ResetSelection();
            ViewState.HasActionError = false;

            if (Club is { } club)
                RefreshTimeChoice(club);

            RaiseViewStateChanged();

            // back through the history: from step 3 the step 2 entry has no data any more and steps back itself
            if (ViewState.Step > 1)
                await _navigationService.GoBackOrNavigateAsync(_historyEntryState, NavigationHelper.GetBookingRoute(_clubId));
        }

        // the whole hall is seen at once, small halls are not enlarged
        private int GetFitZoom()
        {
            var columns = ViewState.Tabs.FirstOrDefault(tab => tab.Key == ViewState.SelectedTabKey)?.Hosts.Max(host => host.Column + 1) ?? 1;

            return MapZoom.GetFit(columns);
        }

        // changing the session invalidates everything the PC selection loaded for the previous one
        private void SessionChanged()
        {
            ViewState.ResetSelection();
            ViewState.HasActionError = false;
            RaiseViewStateChanged();
        }

        private void SetZoom(int zoom)
        {
            ViewState.Zoom = Math.Clamp(zoom, MapZoom.Min, MapZoom.Max);
            RaiseViewStateChanged();
        }

        private bool TryGetStartUtc(out DateTime startUtc)
        {
            startUtc = default;

            return Club is { } club
                   && ViewState.Date is { } date
                   && ViewState.StartTime is { } time
                   && BookingTimeHelper.TryGetStartUtc(club, date, time, out startUtc);
        }

        // false when the club does not exist
        private async Task<bool> LoadSelectionDataAsync(CancellationToken token)
        {
            if (!TryGetStartUtc(out var startUtc))
                return true;

            var duration = ViewState.Duration!.Value;

            var hallsTask = ViewState.Halls is { } loaded
                ? Task.FromResult<BookingHalls?>(loaded)
                : _bookingService.GetHallsAsync(_clubId, token);
            var availabilityTask = _bookingService.GetAvailabilityAsync(_clubId, startUtc, duration, token);
            var pricesTask = _bookingService.GetPricesAsync(_clubId, startUtc, duration, token);

            await Task.WhenAll(hallsTask, availabilityTask, pricesTask);
            token.ThrowIfCancellationRequested();

            if (hallsTask.Result is not { } halls)
                return false;

            var prices = new Dictionary<int, BookingHostGroupPrice>();
            foreach (var price in pricesTask.Result)
                prices[price.HostGroupId] = price;

            var available = availabilityTask.Result.Where(item => item.IsAvailable).Select(item => item.HostId).ToHashSet();

            // a host of a host group without a price for the session cannot be booked, it counts as busy
            var free = halls.Hosts
                .Where(host => available.Contains(host.Id) && prices.TryGetValue(host.HostGroupId, out var price) && price.Price is not null)
                .Select(host => host.Id)
                .ToHashSet();

            ViewState.Halls = halls;
            ViewState.Prices = prices;
            ViewState.FreeHostIds = free;
            ViewState.GroupColors = halls.HostGroups
                .OrderBy(group => group.Name, StringComparer.CurrentCulture)
                .Select((group, index) => (group.Id, Index: index % GroupColorCount))
                .ToDictionary(item => item.Id, item => item.Index);
            ViewState.Tabs = BuildTabs(halls);
            ViewState.SelectedHostIds = ViewState.SelectedHostIds.Where(free.Contains).ToList();
            ViewState.Offer = null;
            if (!ViewState.HasAvailability || ViewState.Tabs.All(tab => tab.Key != ViewState.SelectedTabKey))
            {
                ViewState.SelectedTabKey = (ViewState.Tabs.FirstOrDefault(tab => tab.Hosts.Any(host => free.Contains(host.Host.Id)))
                                            ?? ViewState.Tabs.FirstOrDefault())?.Key ?? 0;
                ViewState.IsMapView = ViewState.Tabs.Count > 0;
                ViewState.Zoom = GetFitZoom();
            }

            ViewState.HasAvailability = true;

            return true;
        }

        private IReadOnlyList<BookingTab> BuildTabs(BookingHalls halls)
        {
            var hostsById = halls.Hosts.ToDictionary(host => host.Id);
            var tabs = new List<BookingTab>();
            var placed = new HashSet<int>();

            foreach (var hall in halls.Halls.OrderBy(hall => hall.DisplayOrder))
            {
                var entries = hall.Hosts.Where(entry => hostsById.ContainsKey(entry.HostId)).ToList();
                if (entries.Count == 0)
                    continue;

                var minRow = entries.Min(entry => entry.Row);
                var minColumn = entries.Min(entry => entry.Column);

                tabs.Add(new BookingTab
                {
                    Key = hall.Id,
                    Name = hall.Name,
                    Hosts = entries
                        .Select(entry => new BookingTabHost { Host = hostsById[entry.HostId], Row = entry.Row - minRow, Column = entry.Column - minColumn })
                        .ToList()
                });

                foreach (var entry in entries)
                    placed.Add(entry.HostId);
            }

            var others = halls.Hosts.Where(host => !placed.Contains(host.Id)).OrderBy(host => host.Number).ToList();

            // without a hall there is nothing to place the hosts on: the club has only the list
            if (others.Count > 0 && tabs.Count > 0)
            {
                tabs.Add(new BookingTab
                {
                    Key = BookingTab.OtherKey,
                    Name = _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_TAB_OTHER)),
                    Hosts = others
                        .Select((host, index) => new BookingTabHost { Host = host, Row = index / OtherTabColumns, Column = index % OtherTabColumns })
                        .ToList()
                });
            }

            return tabs;
        }

        // the shared balance reloads itself on a balance signal: the step only redraws
        private void OnBalanceChanged(object? sender, EventArgs e) => DebounceViewStateChanged();

        // the offer cart lives on the server for a limited time: a new offer for the same hosts keeps the user on the step;
        // a result other than success is returned for the "host already taken" sheet, null when no offer was requested
        private async Task<BookingOfferResult?> RenewOfferAsync(BookingOffer offer, CancellationToken token)
        {
            if (!TryGetStartUtc(out var startUtc))
            {
                ViewState.HasActionError = true;
                return null;
            }

            var hostIds = offer.Hosts.Select(host => host.HostId).ToList();
            var result = await _bookingService.CreateOfferAsync(_clubId, startUtc, ViewState.Duration!.Value, hostIds, token);

            if (result.Code == BookingOfferResultCode.Success && result.Offer is null)
            {
                ViewState.HasActionError = true;
                return null;
            }

            if (result.Offer is { } renewed && result.Code == BookingOfferResultCode.Success)
            {
                ViewState.Offer = renewed;

                if (renewed.MinimumPayment >= renewed.Total)
                    ViewState.AmountKind = BookingAmountKind.Full;
            }

            return result;
        }

        // the wheels stay on the screen, the sheet only tells to choose another time
        private async Task ShowNoOptionsAsync()
        {
            try
            {
                await _dialogService.ShowActionSheetAsync(
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_NO_OPTIONS_TITLE)),
                    $"{_localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_NO_OPTIONS_TEXT))} {_localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_NO_OPTIONS_HINT))}",
                    _localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_CHOOSE_OTHER_TIME)),
                    hasCancel: false);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the booking no options sheet.");
            }
        }

        // the hosts are marked busy; the sheet leads back to the PC selection (fresh availability) or to the session
        private async Task HandleHostsUnavailableAsync(IReadOnlyCollection<int> hostIds)
        {
            try
            {
                var taken = hostIds.ToHashSet();
                ViewState.FreeHostIds = ViewState.FreeHostIds.Where(id => !taken.Contains(id)).ToHashSet();
                ViewState.SelectedHostIds = ViewState.SelectedHostIds.Where(id => !taken.Contains(id)).ToList();
                RaiseViewStateChanged();

                // the map opens on the hall of the taken host
                if (ViewState.Tabs.FirstOrDefault(tab => tab.Hosts.Any(host => taken.Contains(host.Host.Id))) is { } takenTab && takenTab.Key != ViewState.SelectedTabKey)
                    SelectTab(takenTab.Key);

                var dialog = await _dialogService.ShowBookingHostTakenDialogAsync(BuildTakenItems(taken), ViewState.SelectedHostIds.Count > 0);
                var changeTime = false;

                if (dialog.Result == AddComponentResultCode.Opened)
                {
                    var result = await dialog.WaitForResultAsync();
                    changeTime = dialog.Result == AddComponentResultCode.Ok && result?.ChangeTime == true;
                }

                ViewState.Offer = null;

                if (changeTime)
                {
                    await ReturnToSessionAsync();
                    return;
                }

                await RefreshSelectionAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot handle the hosts that are no longer available.");
            }
        }

        // reloads availability and prices and shows the PC selection
        private async Task RefreshSelectionAsync()
        {
            var token = Token;
            ViewState.IsBusy = true;
            ViewState.HasActionError = false;
            RaiseViewStateChanged();

            try
            {
                await LoadSelectionDataAsync(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot reload the booking availability.");
                ViewState.HasActionError = true;
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            // step 3 was opened from step 2: back through the history, so no duplicate step 2 entry is left
            if (ViewState.Step == 3)
                await _navigationService.GoBackOrNavigateAsync(_historyEntryState, NavigationHelper.GetBookingRoute(_clubId, 2));
        }

        private List<BookingHostTakenItem> BuildTakenItems(IReadOnlySet<int> hostIds)
        {
            var halls = ViewState.Halls;
            if (halls is null)
                return [];

            return halls.Hosts
                .Where(host => hostIds.Contains(host.Id))
                .OrderBy(host => host.Number)
                .Select(host => new BookingHostTakenItem { Number = host.Number, GroupName = ViewState.GetGroupName(host.HostGroupId) })
                .ToList();
        }

        private async Task LoadPaymentOptionsAsync(CancellationToken token)
        {
            await ViewState.PaymentOptions.LoadAsync(ct => _paymentService.GetOptionsAsync(ct)!, Logger, "booking payment options", RaiseViewStateChanged, token);

            if (ViewState.PaymentOptions.Value is { Methods.Count: > 0 } options)
                ViewState.PayMethodId = options.Methods[0].Id;
        }

        // the payment screen follows the online payment of the new reservation; a payment that was not completed leaves the reservation not paid
        private async Task PayOnlineAsync(int? reservationId, decimal amount, PaymentStart payment, IDisposable? placeholder)
        {
            PaymentDialogOutcome outcome;

            try
            {
                outcome = (await _dialogService.ShowPaymentDialogAsync(PaymentRequest.Existing(payment, ViewState.PaymentSession, placeholder))).Outcome;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the payment screen of the booking.");
                await CloseUnusedAsync(placeholder);
                outcome = PaymentDialogOutcome.Failed;
            }

            switch (outcome)
            {
                case PaymentDialogOutcome.Completed:
                    await ShowSuccessAsync(reservationId, amount, isPaidOnline: true);
                    break;

                // the reservation exists and holds its hosts: the payment is repeated there, not in a second order
                case PaymentDialogOutcome.Failed:
                    await FinishFlowAsync();
                    OpenReservation(reservationId);
                    break;

                default:
                    await FinishFlowAsync();
                    break;
            }
        }

        private async Task NotifyAsync(string messageKey)
        {
            try
            {
                await _notificationsService.ShowAsync(_localizationService.GetString(messageKey), GoNotificationType.Info);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Cannot show the booking notification.");
            }
        }

        private async Task<IDisposable?> OpenPlaceholderAsync()
        {
            try
            {
                return await _externalLauncher.OpenPlaceholderAsync();
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Cannot open the window for the payment page.");
                return null;
            }
        }

        private async Task CloseUnusedAsync(IDisposable? placeholder)
        {
            if (placeholder is null)
                return;

            try
            {
                await _externalLauncher.ClosePlaceholderAsync(placeholder);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Cannot close the window for the payment page.");
            }
        }

        // the summary of the new reservation is shown over Home
        private async Task ShowSuccessAsync(int? reservationId, decimal paidAmount, bool isPaidOnline)
        {
            // the flow and its state are cleared before the sheet is shown
            var session = ViewState.PaymentSession;
            await FinishFlowAsync();

            if (session is null)
                return;

            try
            {
                var dialog = await _dialogService.ShowBookingSuccessDialogAsync(session, paidAmount, isPaidOnline);
                var result = dialog.Result == AddComponentResultCode.Opened ? await dialog.WaitForResultAsync() : null;

                if (result?.OpenReservation == true)
                    OpenReservation(reservationId);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot show the sheet of the new reservation.");
            }
        }

        // a finished booking opens Home with the flow removed from the back steps (as a finished registration): the
        // history steps back over the flow, the screen it was opened from is replaced by Home, the flow state is cleared
        private async Task FinishFlowAsync()
        {
            await _navigationService.LeaveFlowAsync(_jsRuntimeService, ViewState.FlowEntries);
            _navigationService.NavigateTo(NavigationHelper.HomePage, new NavigationOptions { ReplaceHistoryEntry = true });

            // the booking page is gone, nothing of the finished flow stays in memory
            CancelLoad();
            ViewState.Reset();
        }

        private void OpenReservation(int? id)
        {
            if (id is { } reservationId)
                _navigationService.NavigateTo(NavigationHelper.GetReservationRoute(reservationId), NavigationHelper.InAppNavigation);
        }
    }

    /// <summary>
    /// Zoom steps of the host map, in percent.
    /// </summary>
    public static class MapZoom
    {
        /// <summary>Gets the zoom step.</summary>
        public const int Step = 25;

        /// <summary>Gets the minimum zoom.</summary>
        public const int Min = 50;

        /// <summary>Gets the maximum zoom.</summary>
        public const int Max = 200;

        // width of the map on a narrow phone (without its paddings) and of a seat with its gap at 100 %, in px
        private const int AreaWidth = 328;
        private const int CellWidth = 54;

        /// <summary>
        /// Gets the zoom at which a map of <paramref name="columns"/> columns fits the area width, 100 % at most.
        /// </summary>
        public static int GetFit(int columns)
        {
            var zoom = AreaWidth * 100 / (Math.Max(columns, 1) * CellWidth);
            return Math.Clamp(zoom / Step * Step, Min, 100);
        }
    }
}
