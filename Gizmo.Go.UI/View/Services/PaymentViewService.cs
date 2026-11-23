using Gizmo.Go.Core.Models.Events;
using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Models.Reservation;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.Go.UI.Services.Payment;
using Gizmo.Go.UI.View.States;
using Gizmo.UI;
using Gizmo.UI.View.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services
{
    /// <summary>
    /// The payment sheet: loads the options, starts a top up or a reservation payment, opens the provider page and follows
    /// the payment until it is completed or failed. The result comes from the user hub, from a state check when the app
    /// is resumed and from polling while the payment is awaited. One sheet at a time; it has no route.
    /// </summary>
    [Register()]
    public sealed class PaymentViewService : ViewStateServiceBase<PaymentViewState>
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan TransientFailureRetryDelay = TimeSpan.FromSeconds(1);
        private const int MaxTransientFailureRetries = 1;

        private readonly IPaymentService _paymentService;
        private readonly IReservationService _reservationService;
        private readonly IUserEventsService _userEventsService;
        private readonly IAppLifecycleService _appLifecycleService;
        private readonly IExternalLauncher _externalLauncher;
        private readonly IUserBalanceStateService _balanceStateService;
        private readonly IPaymentSessionService _paymentSessionService;

        // lives while the sheet is shown
        private CancellationTokenSource? _sheetCts;
        private Guid? _intent;

        // a payment event can come before the start call returned: it is applied when the intent is known
        private readonly object _earlyLock = new();
        private readonly List<(Guid Intent, GoPaymentIntentState State)> _earlyResults = [];

        // the top up that was started and not finished: it is canceled when the user leaves it or starts another one
        private Guid? _pendingTopUp;

        private bool _isChecking;

        // a new wait replaces the polling of the previous one
        private int _pollVersion;

        public PaymentViewService(
            PaymentViewState viewState,
            ILogger<PaymentViewService> logger,
            IServiceProvider serviceProvider,
            IPaymentService paymentService,
            IReservationService reservationService,
            IUserEventsService userEventsService,
            IAppLifecycleService appLifecycleService,
            IExternalLauncher externalLauncher,
            IUserBalanceStateService balanceStateService,
            IPaymentSessionService paymentSessionService) : base(viewState, logger, serviceProvider)
        {
            _paymentService = paymentService;
            _reservationService = reservationService;
            _userEventsService = userEventsService;
            _appLifecycleService = appLifecycleService;
            _externalLauncher = externalLauncher;
            _balanceStateService = balanceStateService;
            _paymentSessionService = paymentSessionService;
        }

        /// <summary>
        /// Starts the sheet for the request: loads what it needs and starts the payment when the request asks for it.
        /// </summary>
        public async Task InitializeAsync(PaymentRequest request)
        {
            ReleaseSheet();

            var cts = _sheetCts = new CancellationTokenSource();
            var token = cts.Token;

            ViewState.Reset(request);
            _paymentSessionService.Open(request.IsTopUp);
            RaiseViewStateChanged();

            _userEventsService.EventReceived += OnUserEventReceived;
            _appLifecycleService.Resumed += OnAppResumed;

            try
            {
                await _appLifecycleService.StartWatchingAsync();

                switch (request.Kind)
                {
                    case PaymentRequestKind.Existing:
                        await EnterWaitingAsync(request.Payment!, request.Placeholder, token);
                        break;

                    case PaymentRequestKind.TopUpStart:
                        await StartTopUpAsync(request.Amount!.Value, request.MethodId!.Value, request.Placeholder, token);
                        break;

                    case PaymentRequestKind.ReservationPay:
                        await BeginReservationPayAsync(request.Placeholder, token);
                        break;

                    default:
                        await LoadFormAsync(token);
                        break;
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await CloseUnusedAsync(request.Placeholder);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot start the payment sheet.");
                await CloseUnusedAsync(request.Placeholder);
                SetFailure(null);
            }
        }

        /// <summary>
        /// Leaves the sheet and returns how it was left. An awaited top up is canceled on the server.
        /// </summary>
        public async Task<PaymentDialogResult> CloseAsync()
        {
            var outcome = ViewState.AutoCloseOutcome ?? ViewState.Step switch
            {
                PaymentStep.Success => PaymentDialogOutcome.Completed,
                PaymentStep.Failure => PaymentDialogOutcome.Failed,
                _ => PaymentDialogOutcome.Closed
            };

            if (ViewState.Step == PaymentStep.Waiting && ViewState.Request?.IsTopUp == true && _intent is { } intent)
            {
                ViewState.IsBusy = true;
                RaiseViewStateChanged();

                if (await CancelTopUpAsync(intent))
                    outcome = PaymentDialogOutcome.Completed;
            }

            ReleaseSheet();
            return new PaymentDialogResult { Outcome = outcome };
        }

        /// <summary>
        /// Releases the sheet when its component is removed without a close (the dialog was dismissed from outside).
        /// </summary>
        public void Detach(PaymentRequest request)
        {
            if (ViewState.Request != request)
                return;

            ReleaseSheet();
        }

        public void SelectPreset(decimal amount)
        {
            ViewState.Amount = amount;
            ViewState.IsCustom = false;
            ViewState.AmountError = TopUpAmountError.None;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();
        }

        public void SelectCustom()
        {
            ViewState.IsCustom = true;
            ViewState.Amount = TopUpAmountHelper.TryParse(ViewState.CustomText, out var amount) ? amount : null;
            ViewState.AmountError = TopUpAmountError.None;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();
        }

        public void SetCustomText(string text)
        {
            ViewState.CustomText = text;
            ViewState.IsCustom = true;
            ViewState.Amount = TopUpAmountHelper.TryParse(text, out var amount) ? amount : null;
            ViewState.AmountError = TopUpAmountError.None;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Validates the form and starts the top up.
        /// </summary>
        public async Task SubmitAsync()
        {
            if (ViewState.IsBusy || ViewState.Options is not { } options || _sheetCts is not { } cts)
                return;

            var error = TopUpAmountHelper.Validate(options, ViewState.Amount, ViewState.IsCustom);
            if (error != TopUpAmountError.None || ViewState.MethodId is not { } methodId)
            {
                ViewState.AmountError = error;
                RaiseViewStateChanged();
                return;
            }

            // the window for the payment page is opened in the click, so the browser does not block it
            var placeholder = await OpenPlaceholderAsync();
            await StartTopUpAsync(ViewState.Amount!.Value, methodId, placeholder, cts.Token);
        }

        /// <summary>
        /// Opens the provider payment page again.
        /// </summary>
        public async Task OpenPaymentPageAsync()
        {
            if (ViewState.Payment is not { } payment)
                return;

            try
            {
                await _externalLauncher.OpenAsync(payment.PaymentUrl);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot open the payment page.");
            }
        }

        /// <summary>
        /// "Try again" after a failure or an options load error: the top up form or the reservation payment from the start.
        /// </summary>
        public async Task RetryAsync()
        {
            if (ViewState.IsBusy || ViewState.Request is not { } request || _sheetCts is not { } cts)
                return;

            var token = cts.Token;
            _intent = null;
            ViewState.Payment = null;

            try
            {
                if (request.Kind == PaymentRequestKind.ReservationPay)
                {
                    var placeholder = await OpenPlaceholderAsync();
                    await BeginReservationPayAsync(placeholder, token);
                }
                else
                {
                    await LoadFormAsync(token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot retry the payment.");
                SetFailure(null);
            }
        }

        private async Task LoadFormAsync(CancellationToken token)
        {
            ViewState.Step = PaymentStep.Loading;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();

            if (!await LoadOptionsAsync(token))
                return;

            var options = ViewState.Options!;
            var request = ViewState.Request!;

            if (options.Methods.Count == 0 || (options.Presets.Count == 0 && !options.IsCustomValueAllowed))
            {
                ViewState.Step = PaymentStep.Unavailable;
                RaiseViewStateChanged();
                return;
            }

            // the amount of the request, or of the previous try, is kept; otherwise the first preset
            var amount = ViewState.Amount ?? request.Amount ?? options.Presets.Cast<decimal?>().FirstOrDefault();

            if (amount is { } value)
            {
                var isPreset = options.Presets.Contains(value);
                ViewState.Amount = value;
                ViewState.IsCustom = !isPreset;
                ViewState.CustomText = isPreset ? ViewState.CustomText : value.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
            }
            else
            {
                ViewState.IsCustom = true;
            }

            var methodId = ViewState.MethodId ?? request.MethodId;
            ViewState.MethodId = options.Methods.Any(method => method.Id == methodId) ? methodId : options.Methods[0].Id;
            ViewState.AmountError = TopUpAmountError.None;
            ViewState.Step = PaymentStep.Form;
            RaiseViewStateChanged();
        }

        // false when the options are not available: the step is set
        private async Task<bool> LoadOptionsAsync(CancellationToken token)
        {
            try
            {
                ViewState.Options = await _paymentService.GetOptionsAsync(token);
                ViewState.HasLoadError = false;
                return true;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot load the payment options.");
                ViewState.HasLoadError = true;
                ViewState.Step = PaymentStep.Unavailable;
                RaiseViewStateChanged();
                return false;
            }
        }

        private async Task BeginReservationPayAsync(IDisposable? placeholder, CancellationToken token)
        {
            ViewState.Step = PaymentStep.Loading;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();

            if (!await LoadOptionsAsync(token))
            {
                await CloseUnusedAsync(placeholder);
                return;
            }

            // as the desktop client: the first online method in the order the operator set, no choice
            if (ViewState.Options!.Methods is not [var method, ..])
            {
                await CloseUnusedAsync(placeholder);
                ViewState.Step = PaymentStep.Unavailable;
                RaiseViewStateChanged();
                return;
            }

            ViewState.MethodId = method.Id;
            await StartReservationPayAsync(method.Id, placeholder, token);
        }

        private async Task StartTopUpAsync(decimal amount, int methodId, IDisposable? placeholder, CancellationToken token)
        {
            ViewState.IsBusy = true;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();

            string? errorKey = null;

            try
            {
                // a new top up replaces the previous one that is still waiting
                await CancelPendingTopUpAsync();

                ClearEarlyResults();
                var result = await _paymentService.CreateDepositAsync(amount, methodId, token);

                if (result.Code == DepositResultCode.Success && result.Payment is { } payment)
                {
                    _pendingTopUp = payment.Intent;
                    ViewState.Amount = amount;
                    ViewState.MethodId = methodId;
                    await EnterWaitingAsync(payment, placeholder, token);
                    return;
                }

                errorKey = result.Code switch
                {
                    DepositResultCode.InvalidAmount => nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_AMOUNT),
                    DepositResultCode.MethodUnavailable => nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_METHOD),
                    DepositResultCode.Failed => nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_PROVIDER),
                    _ => nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_GENERAL)
                };
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await CloseUnusedAsync(placeholder);
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot start the top up.");
                errorKey = nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_GENERAL);
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }

            await CloseUnusedAsync(placeholder);

            // a top up started from outside has no form yet: the form is shown with the reason
            if (ViewState.Options is null)
            {
                await LoadFormAsync(token);

                if (ViewState.Step != PaymentStep.Form)
                    return;
            }

            ViewState.ErrorKey = errorKey;
            ViewState.Step = PaymentStep.Form;
            RaiseViewStateChanged();
        }

        private async Task StartReservationPayAsync(int methodId, IDisposable? placeholder, CancellationToken token)
        {
            var reservationId = ViewState.Request!.ReservationId!.Value;

            ViewState.IsBusy = true;
            ViewState.Step = PaymentStep.Loading;
            ViewState.ErrorKey = null;
            RaiseViewStateChanged();

            try
            {
                ClearEarlyResults();
                var result = await _reservationService.PayAsync(reservationId, methodId, token);

                if (result.Code != ReservationPayResultCode.NotPayable && result.Payment is { } payment)
                {
                    await EnterWaitingAsync(payment, placeholder, token);
                    return;
                }

                await CloseUnusedAsync(placeholder);

                if (result.Code == ReservationPayResultCode.NotPayable)
                {
                    ViewState.AutoCloseOutcome = PaymentDialogOutcome.NotPayable;
                    RaiseViewStateChanged();
                    return;
                }

                SetFailure(nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_GENERAL));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                await CloseUnusedAsync(placeholder);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot start the reservation payment.");
                await CloseUnusedAsync(placeholder);
                SetFailure(nameof(Autogenerated.Resources.GO_PAYMENT_ERROR_GENERAL));
            }
            finally
            {
                ViewState.IsBusy = false;
                RaiseViewStateChanged();
            }
        }

        // the payment is started: the provider page is opened and the result is awaited
        private async Task EnterWaitingAsync(PaymentStart payment, IDisposable? placeholder, CancellationToken token)
        {
            _intent = payment.Intent;
            ViewState.Payment = payment;
            ViewState.Step = PaymentStep.Waiting;
            RaiseViewStateChanged();

            try
            {
                if (placeholder is not null)
                    await _externalLauncher.RedirectPlaceholderAsync(placeholder, payment.PaymentUrl, token);
                else
                    await _externalLauncher.OpenAsync(payment.PaymentUrl, token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // a blocked launch is not fatal, the sheet offers the manual button
                Logger.LogWarning(ex, "Cannot open the payment page automatically.");
            }

            // a result that came while the payment was starting
            GoPaymentIntentState? early = null;

            lock (_earlyLock)
            {
                foreach (var result in _earlyResults.Where(result => result.Intent == payment.Intent))
                    early = result.State;

                _earlyResults.Clear();
            }

            if (early is { } earlyState)
            {
                await HandleStateAsync(earlyState);
                return;
            }

            _ = PollAsync(++_pollVersion, token);
        }

        private async Task PollAsync(int version, CancellationToken token)
        {
            var failures = 0;

            while (!token.IsCancellationRequested && version == _pollVersion && ViewState.Step == PaymentStep.Waiting)
            {
                try
                {
                    await Task.Delay(PollInterval, token);
                    await CheckStateAsync(token);
                    failures = 0;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (failures < MaxTransientFailureRetries)
                    {
                        failures++;
                        Logger.LogWarning(ex, "Payment state check failed. Retry {Attempt}/{MaxAttempts}.", failures, MaxTransientFailureRetries);

                        try
                        {
                            await Task.Delay(TransientFailureRetryDelay, token);
                        }
                        catch (OperationCanceledException)
                        {
                            return;
                        }

                        continue;
                    }

                    // the waiting goes on, the next check comes with the next interval, the page can be opened again by hand
                    Logger.LogError(ex, "Payment state check failed.");
                    failures = 0;
                }
            }
        }

        private async Task CheckStateAsync(CancellationToken token)
        {
            if (_isChecking || _intent is not { } intent || ViewState.Step != PaymentStep.Waiting)
                return;

            _isChecking = true;

            try
            {
                // a reservation payment (paying a reservation, booking with a payment) expires on the server when abandoned
                var status = ViewState.Request?.IsTopUp == false
                    ? await _reservationService.GetPaymentStateAsync(intent, token)
                    : await _paymentService.GetStateAsync(intent, token);

                if (token.IsCancellationRequested || _intent != intent)
                    return;

                // an unknown intent cannot be completed
                await HandleStateAsync(status?.State ?? GoPaymentIntentState.Failed);
            }
            finally
            {
                _isChecking = false;
            }
        }

        private async Task HandleStateAsync(GoPaymentIntentState state)
        {
            if (ViewState.Step != PaymentStep.Waiting)
                return;

            switch (state)
            {
                case GoPaymentIntentState.Pending:
                case GoPaymentIntentState.Captured:
                    return;

                case GoPaymentIntentState.Completed:
                    await CompleteAsync();
                    break;

                default:
                    SetFailure(null);
                    break;
            }
        }

        private async Task CompleteAsync()
        {
            if (_pendingTopUp == _intent)
                _pendingTopUp = null;

            if (ViewState.Request?.IsTopUp == true)
            {
                // the toast of this top up is not shown: the sheet shows it; the balance is read again at once
                _paymentSessionService.MarkTopUpShown();
                ViewState.Step = PaymentStep.Success;
                RaiseViewStateChanged();
                await RefreshBalanceAsync();
                return;
            }

            ViewState.AutoCloseOutcome = PaymentDialogOutcome.Completed;
            RaiseViewStateChanged();
        }

        private void SetFailure(string? errorKey)
        {
            if (_pendingTopUp == _intent)
                _pendingTopUp = null;

            ViewState.ErrorKey = errorKey;
            ViewState.IsBusy = false;
            ViewState.Step = PaymentStep.Failure;
            RaiseViewStateChanged();
        }

        private async Task RefreshBalanceAsync()
        {
            try
            {
                await _balanceStateService.RefreshAsync();
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Cannot refresh the balance after the payment.");
            }
        }

        private async void OnUserEventReceived(object? sender, UserEvent userEvent)
        {
            try
            {
                var (intent, state) = userEvent switch
                {
                    UserPaymentCompletedEvent completed => (completed.Intent, GoPaymentIntentState.Completed),
                    UserPaymentFailedEvent failed => (failed.Intent, failed.State),
                    _ => (Guid.Empty, GoPaymentIntentState.Pending)
                };

                if (intent == Guid.Empty)
                    return;

                if (_intent is not { } current)
                {
                    // the start call has not returned yet
                    lock (_earlyLock)
                        _earlyResults.Add((intent, state));

                    return;
                }

                if (intent == current)
                    await HandleStateAsync(state);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot handle the payment event.");
            }
        }

        // the hub is often disconnected while the app is in the background: the state is asked on return
        private async void OnAppResumed(object? sender, EventArgs e)
        {
            if (_sheetCts is not { } cts)
                return;

            try
            {
                await CheckStateAsync(cts.Token);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Payment state check on app resume failed.");
            }
        }

        private async Task CancelPendingTopUpAsync()
        {
            if (_pendingTopUp is not { } intent)
                return;

            _pendingTopUp = null;
            await CancelTopUpAsync(intent);
        }

        // true when the payment was already completed
        private async Task<bool> CancelTopUpAsync(Guid intent)
        {
            if (_pendingTopUp == intent)
                _pendingTopUp = null;

            try
            {
                var status = await _paymentService.CancelAsync(intent);

                if (status?.State != GoPaymentIntentState.Completed)
                    return false;

                await RefreshBalanceAsync();
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Cannot cancel the top up.");
                return false;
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

        private void ClearEarlyResults()
        {
            lock (_earlyLock)
                _earlyResults.Clear();

            _intent = null;
        }

        private void ReleaseSheet()
        {
            _userEventsService.EventReceived -= OnUserEventReceived;
            _appLifecycleService.Resumed -= OnAppResumed;

            // the running tasks keep their canceled token, the source is not needed any more
            _sheetCts?.Cancel();
            _sheetCts?.Dispose();
            _sheetCts = null;
            _intent = null;
            _isChecking = false;

            lock (_earlyLock)
                _earlyResults.Clear();

            _paymentSessionService.Close();
        }
    }
}
