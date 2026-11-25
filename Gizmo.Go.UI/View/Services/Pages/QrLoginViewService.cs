using Gizmo.Go.Core.Models.HostLogin;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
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
    /// Login on a club PC by the QR code of its login screen. The page owns the camera and the decoder and passes the scanned
    /// text here; the view service reads the host guids from it.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.QrLoginRoute)]
    public sealed class QrLoginViewService : ViewStateServiceBase<QrLoginViewState>
    {
        private static readonly TimeSpan SuccessDelay = TimeSpan.FromSeconds(3);

        private readonly IHostLoginService _hostLoginService;
        private readonly ICameraPermissionService _cameraPermissionService;
        private readonly NavigationService _navigationService;

        private CancellationTokenSource? _successCts;

        // changes when the screen is left or reset: a request that finishes later is ignored
        private int _session;

        // the guids read from the scanned code, sent again with the reservation pin
        private Guid? _hostGuid;
        private Guid? _branchGuid;

        public QrLoginViewService(
            QrLoginViewState viewState,
            ILogger<QrLoginViewService> logger,
            IServiceProvider serviceProvider,
            IHostLoginService hostLoginService,
            ICameraPermissionService cameraPermissionService,
            NavigationService navigationService) : base(viewState, logger, serviceProvider)
        {
            _hostLoginService = hostLoginService;
            _cameraPermissionService = cameraPermissionService;
            _navigationService = navigationService;
        }

        /// <summary>
        /// Resets the screen to scanning.
        /// </summary>
        public void Reset()
        {
            CancelSuccessTimer();
            _session++;
            ClearPin();
            SetState(QrLoginState.Scanning);
        }

        /// <summary>
        /// Asks the platform for the camera permission before the page starts the scanner.
        /// </summary>
        /// <returns>True when the scanner may be started; false when the permission was refused (the screen shows it).</returns>
        public async Task<bool> PrepareCameraAsync()
        {
            bool granted;

            try
            {
                granted = await _cameraPermissionService.RequestAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot request the camera permission.");
                granted = false;
            }

            if (!granted)
                SetState(QrLoginState.CameraDenied);

            return granted;
        }

        /// <summary>
        /// Shows the camera problem reported by the scanner script.
        /// </summary>
        /// <param name="kind">Scanner result: insecure, nocamera, denied or error.</param>
        public void SetCameraError(string kind) =>
            SetState(kind switch
            {
                "denied" => QrLoginState.CameraDenied,
                "insecure" or "nocamera" => QrLoginState.CameraUnavailable,
                _ => QrLoginState.CameraError,
            });

        /// <summary>
        /// Reads the host and branch guids from the scanned QR code text, sends them to the server and shows the result.
        /// </summary>
        /// <param name="code">The scanned QR code text.</param>
        /// <param name="historyEntryState">History entry state of the current screen (the success screen leaves through it).</param>
        public async Task SubmitAsync(string code, string? historyEntryState)
        {
            // one request at a time; a code decoded while a result is shown is ignored
            if (ViewState.State != QrLoginState.Scanning)
                return;

            // the scanner stops after every decoded code, so a text that is not a host code still ends with a result
            if (!HostQrCodeParser.TryParse(code, out var hostGuid, out var branchGuid))
            {
                ViewState.ErrorKey = QrLoginMessageHelper.NotHostCodeKey;
                SetState(QrLoginState.Failure);
                return;
            }

            var session = _session;
            SetState(QrLoginState.Sending);

            HostLoginResult? result = null;

            try
            {
                result = await _hostLoginService.LoginAsync(hostGuid, branchGuid);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot log in by the QR code.");
            }

            // the user left the screen while the request ran
            if (session != _session)
                return;

            if (result is { Code: HostLoginResultCode.PinRequired or HostLoginResultCode.PinInvalid })
            {
                _hostGuid = hostGuid;
                _branchGuid = branchGuid;
                ViewState.Pin = null;
                ViewState.IsPinInvalid = false;
                SetState(QrLoginState.PinRequired);
                return;
            }

            ShowResult(result, historyEntryState);
        }

        /// <summary>
        /// Stores the reservation PIN typed by the user.
        /// </summary>
        /// <param name="value">PIN text.</param>
        public void SetPin(string? value)
        {
            ViewState.Pin = value;
            ViewState.IsPinInvalid = false;
            RaiseViewStateChanged();
        }

        /// <summary>
        /// Sends the guids of the scanned code again with the reservation PIN.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen (the success screen leaves through it).</param>
        public async Task SubmitPinAsync(string? historyEntryState)
        {
            var pin = ViewState.Pin?.Trim();

            if (ViewState.State != QrLoginState.PinRequired || ViewState.IsSendingPin || string.IsNullOrEmpty(pin) || _hostGuid is null)
                return;

            var session = _session;
            ViewState.IsSendingPin = true;
            RaiseViewStateChanged();

            HostLoginResult? result = null;

            try
            {
                result = await _hostLoginService.LoginAsync(_hostGuid.Value, _branchGuid, pin);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot log in by the QR code with the reservation PIN.");
            }

            if (session != _session)
                return;

            ViewState.IsSendingPin = false;

            // the pin did not match: the same reservation still holds the PC
            if (result is { Code: HostLoginResultCode.PinInvalid or HostLoginResultCode.PinRequired })
            {
                ViewState.IsPinInvalid = true;
                RaiseViewStateChanged();
                return;
            }

            ShowResult(result, historyEntryState);
        }

        /// <summary>
        /// Returns to scanning after a failure or a camera error; the page restarts the scanner.
        /// </summary>
        public void Retry()
        {
            ClearPin();
            SetState(QrLoginState.Scanning);
        }

        /// <summary>
        /// Leaves the screen (every close button and the success timer): back through the history, or Home when the screen
        /// was opened directly.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public Task CloseAsync(string? historyEntryState)
        {
            CancelSuccessTimer();
            _session++;
            return _navigationService.GoBackOrNavigateAsync(historyEntryState, NavigationHelper.HomePage);
        }

        protected override Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            Reset();
            return base.OnNavigatedIn(navigationParameters, cancellationToken);
        }

        protected override Task OnNavigatedOut(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            CancelSuccessTimer();
            _session++;
            return base.OnNavigatedOut(navigationParameters, cancellationToken);
        }

        private void ShowResult(HostLoginResult? result, string? historyEntryState)
        {
            if (result is { Code: HostLoginResultCode.Success })
            {
                ViewState.BranchName = result.BranchName;
                SetState(QrLoginState.Success);
                StartSuccessTimer(historyEntryState);
                return;
            }

            ViewState.ErrorKey = QrLoginMessageHelper.GetErrorKey(result?.Code ?? HostLoginResultCode.Failed);
            SetState(QrLoginState.Failure);
        }

        private void ClearPin()
        {
            _hostGuid = null;
            _branchGuid = null;
            ViewState.Pin = null;
            ViewState.IsPinInvalid = false;
            ViewState.IsSendingPin = false;
        }

        private void SetState(QrLoginState state)
        {
            ViewState.State = state;
            RaiseViewStateChanged();
        }

        private void StartSuccessTimer(string? historyEntryState)
        {
            CancelSuccessTimer();

            var cts = _successCts = new CancellationTokenSource();
            _ = CloseAfterDelayAsync(cts, historyEntryState);
        }

        // fire-and-forget by design: the timer ends the success screen
        private async Task CloseAfterDelayAsync(CancellationTokenSource cts, string? historyEntryState)
        {
            try
            {
                await Task.Delay(SuccessDelay, cts.Token);

                if (!cts.IsCancellationRequested)
                    await CloseAsync(historyEntryState);
            }
            catch (OperationCanceledException)
            {
                // the screen was closed first
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot leave the QR login success screen.");
            }
        }

        private void CancelSuccessTimer()
        {
            _successCts?.Cancel();
            _successCts = null;
        }
    }
}
