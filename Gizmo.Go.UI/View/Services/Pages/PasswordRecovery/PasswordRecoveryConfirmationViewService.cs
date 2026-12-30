using Gizmo.Go.Core.Models.PasswordRecovery;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Components;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.PasswordRecovery;
using Gizmo.Go.UI.Services.Registration;
using Gizmo.Go.UI.View.States.Pages.PasswordRecovery;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Gizmo.UI;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services.Pages.PasswordRecovery
{
    [Register]
    [Route(NavigationHelper.PasswordRecoveryConfirmationRoute)]
    public sealed class PasswordRecoveryConfirmationViewService : ValidatingViewStateServiceBase<PasswordRecoveryConfirmationViewState>
    {
        private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(4);
        private static readonly TimeSpan TokenPollInterval = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan TransientFailureRetryDelay = TimeSpan.FromSeconds(1);
        private const int MaxTransientFailureRetries = 1;

        private readonly IPasswordRecoveryService _passwordRecoveryService;
        private readonly IPasswordRecoverySessionService _session;
        private readonly ILocalizationService _localizationService;
        private readonly IExternalLauncher _externalLauncher;
        private readonly IAppLifecycleService _appLifecycleService;
        private readonly IPhoneValidationService _phoneValidationService;
        private readonly CountdownTimer _timer = new();
        private CancellationTokenSource? _asyncActionCts;
        private bool _isChecking;
        private bool _isActive;

        public PasswordRecoveryConfirmationViewService(
            PasswordRecoveryConfirmationViewState viewState,
            ILogger<PasswordRecoveryConfirmationViewService> logger,
            IServiceProvider serviceProvider,
            IPasswordRecoveryService passwordRecoveryService,
            IPasswordRecoverySessionService session,
            ILocalizationService localizationService,
            IExternalLauncher externalLauncher,
            IAppLifecycleService appLifecycleService,
            IPhoneValidationService phoneValidationService) : base(viewState, logger, serviceProvider)
        {
            _phoneValidationService = phoneValidationService;
            _passwordRecoveryService = passwordRecoveryService;
            _session = session;
            _localizationService = localizationService;
            _externalLauncher = externalLauncher;
            _appLifecycleService = appLifecycleService;
        }

        public void SetConfirmationCode(string value)
        {
            ViewState.ConfirmationCode = value;
            ViewState.ErrorMessage = null;
            ValidateProperty(() => ViewState.ConfirmationCode);
        }

        public ValueTask SetDigitAsync(int index, string raw)
        {
            if (index < 0 || index >= ViewState.Digits.Length)
                return ValueTask.CompletedTask;

            ViewState.Digits[index] = new string(raw.Where(char.IsLetterOrDigit).Take(1).Select(char.ToUpperInvariant).ToArray());
            SetConfirmationCode(string.Concat(ViewState.Digits));
            ViewState.RaiseChanged();
            return ValueTask.CompletedTask;
        }

        public ValueTask ClearDigitAsync(int index)
        {
            if (index < 0 || index >= ViewState.Digits.Length)
                return ValueTask.CompletedTask;

            ViewState.Digits[index] = string.Empty;
            SetConfirmationCode(string.Concat(ViewState.Digits));
            ViewState.RaiseChanged();
            return ValueTask.CompletedTask;
        }

        public Task NavigateBackAsync()
        {
            NavigateToMethodsOr(NavigationHelper.PasswordRecoveryDestinationRoute);
            return Task.CompletedTask;
        }

        // "Choose another method": the other methods of the account, otherwise another way to find it
        public Task NavigateToAlternativeAsync()
        {
            NavigateToMethodsOr(NavigationHelper.PasswordRecoveryKindRoute);
            return Task.CompletedTask;
        }

        // "Change number" / "Change email" opens the input again
        public Task NavigateToDestinationAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryDestinationRoute);
            return Task.CompletedTask;
        }

        private void NavigateToMethodsOr(string route)
        {
            if (_session.AvailableMethods.Count > 1)
            {
                _session.SetShowAllProviders(true);
                route = NavigationHelper.PasswordRecoveryRoute;
            }

            NavigationService.NavigateTo(route);
        }

        public async Task CallAsync()
        {
            ViewState.Status = ConfirmationStatus.Waiting;
            ViewState.RaiseChanged();

            try
            {
                await _externalLauncher.OpenAsync("tel:" + string.Concat(_session.CallPhoneNumber.Where(c => !char.IsWhiteSpace(c))));
            }
            catch (Exception ex)
            {
                // the user can dial the number of the instruction
                Logger.LogWarning(ex, "Cannot open the phone app.");
            }
        }

        public void ShowInstruction()
        {
            ViewState.Status = ConfirmationStatus.Instruction;
            ViewState.RaiseChanged();
        }

        /// <summary>
        /// Starts the failed confirmation again by the same method.
        /// </summary>
        public async Task RetryAsync()
        {
            if (ViewState.IsLoading || _session.ActiveProvider is not { } provider || _session.IdentifierKind is not { } identifierKind)
                return;

            ViewState.IsLoading = true;
            ViewState.RaiseChanged();

            try
            {
                var outcome = await PasswordRecoveryStartOutcome.StartAsync(_passwordRecoveryService, _session, _localizationService, provider, identifierKind);

                if (_isActive && outcome is PasswordRecoveryStartOutcome.Result.Started)
                    await ShowActionAsync(default);
            }
            catch (Exception ex)
            {
                // the page keeps the failed state
                Logger.LogError(ex, "Password recovery start error.");
            }
            finally
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
            }
        }

        // mobile deviation: the QR code is replaced by opening the link (or the manual "Open" button)
        public async Task OpenAsync()
        {
            if (string.IsNullOrEmpty(ViewState.RedirectUrl))
                return;

            try
            {
                await _externalLauncher.OpenAsync(ViewState.RedirectUrl);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot open the password recovery redirect link.");
            }
        }

        public async Task ConfirmAsync(CancellationToken cancellationToken = default)
        {
            if (ViewState.IsLoading)
                return;

            ViewState.IsLoading = true;
            ViewState.ErrorMessage = null;
            ViewState.RaiseChanged();

            Validate();

            if (ViewState.IsValid != true)
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
                return;
            }

            try
            {
                var result = await _passwordRecoveryService.ConfirmCodeAsync(_session.Token, ViewState.ConfirmationCode, cancellationToken);

                switch (result)
                {
                    case PasswordRecoveryConfirmCode.Success:
                        _session.SetTokenConfirmed(true);
                        NavigationService.NavigateTo(NavigationHelper.PasswordRecoverySetNewPasswordRoute);
                        break;

                    case PasswordRecoveryConfirmCode.InvalidToken:
                    case PasswordRecoveryConfirmCode.ExpiredToken:
                    case PasswordRecoveryConfirmCode.UsedToken:
                    case PasswordRecoveryConfirmCode.InvalidConfirmationCode:
                        ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_USER_CONFIRMATION_CONFIRMATION_CODE_IS_INVALID));
                        break;

                    default:
                        ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Confirm password recovery code error.");
                ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
            }
            finally
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
            }
        }

        public async ValueTask RestartTimerAsync(CancellationToken cancellationToken = default)
        {
            if (ViewState.IsLoading)
                return;

            if (_session.Action != PasswordRecoveryAction.Code)
                return;

            ViewState.IsLoading = true;
            ViewState.ErrorMessage = null;
            ViewState.RaiseChanged();

            try
            {
                var provider = _session.ActiveProvider;
                var identifierKind = _session.IdentifierKind;
                if (provider is null || identifierKind is null)
                {
                    ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
                    return;
                }

                var result = await _passwordRecoveryService.StartAsync(new PasswordRecoveryStartRequest
                {
                    MethodId = provider.MethodId,
                    IdentifierKind = identifierKind.Value,
                    Value = _session.MatchValue
                }, cancellationToken);

                if (result is PasswordRecoveryStartResult.CodeInputRequired r)
                {
                    _session.SetStartResult(
                        r.Token,
                        r.Destination ?? _session.Destination,
                        r.CodeLength,
                        r.ExpiresInSeconds);
                    _ = StartTimerAsync();
                }
                else
                {
                    ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Resend recovery code error.");
                ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
            }
            finally
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
            }
        }

        protected override async Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            CancelTimer();
            CancelAsyncActionPolling();

            if (string.IsNullOrEmpty(_session.Token))
            {
                NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryRoute);
                return;
            }

            _isActive = true;
            ViewState.IsLoading = false;
            ViewState.IdentifierKind = _session.IdentifierKind ?? PasswordRecoveryIdentifierKind.Username;

            await ShowActionAsync(cancellationToken);

            if (_session.Action is PasswordRecoveryAction.Redirect or PasswordRecoveryAction.Call)
            {
                _appLifecycleService.Resumed -= OnAppResumed;
                _appLifecycleService.Resumed += OnAppResumed;
                await _appLifecycleService.StartWatchingAsync();
            }
        }

        private async Task ShowActionAsync(CancellationToken cancellationToken)
        {
            CancelTimer();
            CancelAsyncActionPolling();

            ViewState.ConfirmationCode = string.Empty;
            ViewState.Digits = CreateDigits(_session.CodeLength);
            ViewState.Action = _session.Action;
            ViewState.RedirectUrl = _session.RedirectUrl;
            ViewState.CallPhoneNumber = _session.CallPhoneNumber;
            ViewState.MethodName = _session.ActiveProvider?.Name ?? string.Empty;
            ViewState.ChannelGuid = _session.ActiveProvider?.ChannelGuid ?? Guid.Empty;
            ViewState.ErrorMessage = null;
            ResetValidationState();

            switch (_session.Action)
            {
                case PasswordRecoveryAction.Code:
                    ViewState.IsEmailChannel = (_session.ActiveProvider?.Channel ?? PasswordRecoveryChannel.Email) == PasswordRecoveryChannel.Email;
                    ViewState.Destination = await GetDestinationAsync(ViewState.IsEmailChannel, cancellationToken);
                    ViewState.RaiseChanged();
                    _ = StartTimerAsync();
                    break;

                case PasswordRecoveryAction.Redirect:
                    if (string.IsNullOrEmpty(_session.RedirectUrl))
                    {
                        Logger.LogWarning("Password recovery redirect result carried no redirect url.");
                        SetFailed();
                        break;
                    }

                    ViewState.Status = ConfirmationStatus.Waiting;
                    ViewState.RaiseChanged();
                    await OpenRedirectAsync(_session.RedirectUrl, cancellationToken);
                    StartAsyncActionPolling();
                    break;

                case PasswordRecoveryAction.Call:
                    ViewState.Status = ConfirmationStatus.Instruction;
                    ViewState.UserPhone = _session.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone
                        ? await FormatEnteredPhoneAsync(cancellationToken)
                        : null;
                    ViewState.RaiseChanged();
                    StartAsyncActionPolling();
                    break;

                default:
                    NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryRoute);
                    break;
            }
        }

        protected override Task OnNavigatedOut(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            _isActive = false;
            _appLifecycleService.Resumed -= OnAppResumed;
            CancelTimer();
            CancelAsyncActionPolling();
            return base.OnNavigatedOut(navigationParameters, cancellationToken);
        }

        protected override void OnValidate(FieldIdentifier fieldIdentifier, ValidationTrigger validationTrigger)
        {
            if (fieldIdentifier.FieldEquals(() => ViewState.ConfirmationCode) &&
                ViewState.ConfirmationCode.Length != _session.CodeLength)
            {
                AddError(() => ViewState.ConfirmationCode, _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_CONFIRMATION_CODE_LENGTH_ERROR), _session.CodeLength));
            }
        }

        // the entered contact is shown in full; recovery by another identifier shows the masked value of the server
        private async Task<string> GetDestinationAsync(bool isEmail, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(_session.MatchValue))
                return _session.Destination;

            return (_session.IdentifierKind, isEmail) switch
            {
                (PasswordRecoveryIdentifierKind.Email, true) => _session.MatchValue,
                (PasswordRecoveryIdentifierKind.MobilePhone, false) => await FormatEnteredPhoneAsync(cancellationToken),
                _ => _session.Destination
            };
        }

        private async Task<string> FormatEnteredPhoneAsync(CancellationToken cancellationToken) =>
            PhoneFormatting.Format(_session.MatchValue, await _phoneValidationService.GetCountriesAsync(cancellationToken));

        private Task StartTimerAsync()
        {
            const int seconds = 90;
            return _timer.StartAsync(seconds, secs =>
            {
                ViewState.SecondsLeft = secs;
                ViewState.RaiseChanged();
                return Task.CompletedTask;
            }, Logger);
        }

        private void CancelTimer() => _timer.Cancel();

        private void StartAsyncActionPolling()
        {
            CancelAsyncActionPolling();
            _asyncActionCts = new CancellationTokenSource();
            _ = PollTokenConfirmationAsync(_asyncActionCts.Token);
            _ = ExpireAfterDelayAsync(_asyncActionCts.Token);
        }

        private static string[] CreateDigits(int codeLength)
        {
            var digits = new string[codeLength > 0 ? codeLength : 6];
            Array.Fill(digits, string.Empty);
            return digits;
        }

        private async Task OpenRedirectAsync(string redirectUrl, CancellationToken cancellationToken)
        {
            try
            {
                await _externalLauncher.RedirectPlaceholderAsync(null, redirectUrl, cancellationToken);
            }
            catch (Exception ex)
            {
                // a blocked launch is not fatal, the page offers the manual button
                Logger.LogWarning(ex, "Cannot open the password recovery redirect link automatically.");
            }
        }

        private async void OnAppResumed(object? sender, EventArgs e)
        {
            var cancellationToken = _asyncActionCts?.Token;
            if (cancellationToken is null)
                return;

            try
            {
                await CheckTokenConfirmedAsync(cancellationToken.Value);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Password recovery token check on app resume failed.");
            }
        }

        private async Task PollTokenConfirmationAsync(CancellationToken cancellationToken)
        {
            var transientFailureCount = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    if (await CheckTokenConfirmedAsync(cancellationToken))
                        return;

                    transientFailureCount = 0;

                    await Task.Delay(TokenPollInterval, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (transientFailureCount < MaxTransientFailureRetries)
                    {
                        transientFailureCount++;
                        Logger.LogWarning(ex, "Password recovery token polling failed. Retrying {Attempt}/{MaxAttempts}.", transientFailureCount, MaxTransientFailureRetries);

                        try
                        {
                            await Task.Delay(TransientFailureRetryDelay, cancellationToken);
                        }
                        catch (OperationCanceledException)
                        {
                            return;
                        }

                        continue;
                    }

                    Logger.LogError(ex, "Password recovery token polling failed.");
                    SetFailed();
                    return;
                }
            }
        }

        /// <returns>true when the token is confirmed and the navigation was performed.</returns>
        private async Task<bool> CheckTokenConfirmedAsync(CancellationToken cancellationToken)
        {
            if (_isChecking)
                return false;

            _isChecking = true;
            try
            {
                var result = await _passwordRecoveryService.IsTokenConfirmedAsync(_session.Token, cancellationToken);

                if (!result.IsConfirmed)
                    return false;

                _session.SetTokenConfirmed(true);
                CancelAsyncActionPolling();
                NavigationService.NavigateTo(NavigationHelper.PasswordRecoverySetNewPasswordRoute);
                return true;
            }
            finally
            {
                _isChecking = false;
            }
        }

        private async Task ExpireAfterDelayAsync(CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(_session.ExpiresInSeconds > 0 ? TimeSpan.FromSeconds(_session.ExpiresInSeconds) : DefaultLifetime, cancellationToken);
                SetFailed();
            }
            catch (OperationCanceledException)
            {
                // Navigation or successful confirmation cancelled the timer.
            }
        }

        private void SetFailed()
        {
            CancelAsyncActionPolling();
            ViewState.Status = ConfirmationStatus.Failed;
            ViewState.RaiseChanged();
        }

        private void CancelAsyncActionPolling()
        {
            if (_asyncActionCts is null)
                return;

            _asyncActionCts.Cancel();
            _asyncActionCts.Dispose();
            _asyncActionCts = null;
        }
    }
}
