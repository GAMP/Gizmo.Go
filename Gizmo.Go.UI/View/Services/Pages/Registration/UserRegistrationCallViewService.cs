using Gizmo.Go.Core.Models.Registration;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Components;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.Registration;
using Gizmo.Go.UI.View.States.Pages.Registration;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services.Pages.Registration
{
    /// <summary>
    /// Confirmation of the phone by calling the club. The server confirms the token when the call comes, so the state
    /// is polled from the start: the user can call without the button of the page.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.RegistrationCallRoute)]
    public sealed class UserRegistrationCallViewService : ViewStateServiceBase<UserRegistrationCallViewState>
    {
        private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(4);
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
        private const int MaxFailedChecks = 2;

        public UserRegistrationCallViewService(
            UserRegistrationCallViewState viewState,
            ILogger<UserRegistrationCallViewService> logger,
            IServiceProvider serviceProvider,
            IUserRegistrationService registrationService,
            IRegistrationSessionService registrationSession,
            IPhoneValidationService phoneValidationService,
            IExternalLauncher externalLauncher) : base(viewState, logger, serviceProvider)
        {
            _registrationService = registrationService;
            _registrationSession = registrationSession;
            _phoneValidationService = phoneValidationService;
            _externalLauncher = externalLauncher;
        }

        private readonly IUserRegistrationService _registrationService;
        private readonly IRegistrationSessionService _registrationSession;
        private readonly IPhoneValidationService _phoneValidationService;
        private readonly IExternalLauncher _externalLauncher;

        private RegistrationProvider? _codeProvider;
        private CancellationTokenSource? _pollingCts;
        private bool _isActive;

        public async Task CallAsync()
        {
            ViewState.Status = ConfirmationStatus.Waiting;
            ViewState.RaiseChanged();

            try
            {
                await _externalLauncher.OpenAsync("tel:" + string.Concat(_registrationSession.Destination.Where(c => !char.IsWhiteSpace(c))));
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

        public Task RetryAsync() => RestartAsync(_registrationSession.SelectedProvider);

        /// <summary>
        /// Sends a code to the same phone instead of the call.
        /// </summary>
        public Task RequestCodeAsync() => RestartAsync(_codeProvider);

        public Task ContinueAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.RegistrationBasicFieldsRoute);
            return Task.CompletedTask;
        }

        public Task NavigateBackAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.RegistrationPhoneRoute);
            return Task.CompletedTask;
        }

        protected override async Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            if (_registrationSession.Flow != RegistrationFlow.Call || string.IsNullOrEmpty(_registrationSession.Token))
            {
                NavigationService.NavigateTo(NavigationHelper.RegistrationProvidersRoute);
                return;
            }

            _isActive = true;
            _codeProvider = null;
            ViewState.IsCodeAvailable = false;
            ViewState.IsLoading = false;
            ShowStarted();

            var countries = await _phoneValidationService.GetCountriesAsync(cancellationToken);
            ViewState.UserPhone = PhoneFormatting.Format(_registrationSession.ActualContact ?? string.Empty, countries);
            ViewState.RaiseChanged();

            try
            {
                _codeProvider = (await _registrationService.GetMethodsAsync(cancellationToken))
                    .OrderByDescending(p => p.IsPrimary)
                    .FirstOrDefault(p => p.IsPhoneCode());
                ViewState.IsCodeAvailable = _codeProvider is not null;
                ViewState.RaiseChanged();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // the call still works, only the link to the code is hidden
                Logger.LogError(ex, "Failed to load the phone confirmation methods.");
            }
        }

        protected override Task OnNavigatedOut(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            _isActive = false;
            CancelPolling();
            return base.OnNavigatedOut(navigationParameters, cancellationToken);
        }

        private void ShowStarted()
        {
            CancelPolling();

            ViewState.CallNumber = _registrationSession.Destination;
            ViewState.Status = ConfirmationStatus.Instruction;
            ViewState.RaiseChanged();

            var lifetime = _registrationSession.ExpiresInSeconds > 0
                ? TimeSpan.FromSeconds(_registrationSession.ExpiresInSeconds)
                : DefaultLifetime;

            _pollingCts = new CancellationTokenSource();
            _ = PollAsync(_registrationSession.Token, lifetime, _pollingCts.Token);
        }

        private async Task RestartAsync(RegistrationProvider? provider)
        {
            if (ViewState.IsLoading || provider is null)
                return;

            ViewState.IsLoading = true;
            ViewState.RaiseChanged();

            try
            {
                var result = await RegistrationPhoneStart.StartAsync(
                    _registrationService,
                    _registrationSession,
                    provider,
                    _registrationSession.ActualContact ?? string.Empty,
                    _registrationSession.Country);

                // the user has left the page meanwhile
                if (!_isActive)
                    return;

                if (result is RegistrationStartResult.CallRequired)
                {
                    ShowStarted();
                }
                else if (RegistrationPhoneStart.GetRoute(result) is { } route)
                {
                    NavigationService.NavigateTo(route);
                }
                else
                {
                    Logger.LogWarning("Registration phone start failed for method {MethodId}: {Result}", provider.MethodId, result);
                    NavigateToProvidersWithFailure(provider);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Registration phone start error.");

                if (_isActive)
                    NavigateToProvidersWithFailure(provider);
            }
            finally
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
            }
        }

        private void NavigateToProvidersWithFailure(RegistrationProvider provider)
        {
            _registrationSession.SetFailedProviderChannelGuid(provider.ChannelGuid);
            NavigationService.NavigateTo(NavigationHelper.RegistrationProvidersRoute);
        }

        private async Task PollAsync(string token, TimeSpan lifetime, CancellationToken cancellationToken)
        {
            var expiresAt = DateTime.UtcNow + lifetime;
            var failedChecks = 0;

            try
            {
                while (DateTime.UtcNow < expiresAt && failedChecks < MaxFailedChecks)
                {
                    await Task.Delay(PollInterval, cancellationToken);

                    try
                    {
                        var result = await _registrationService.IsTokenConfirmedAsync(token, cancellationToken);
                        failedChecks = 0;

                        if (result.UserAlreadyExists)
                        {
                            NavigationService.NavigateTo(NavigationHelper.LoginPage);
                            return;
                        }

                        if (result.IsConfirmed)
                        {
                            ViewState.Status = ConfirmationStatus.Confirmed;
                            ViewState.RaiseChanged();
                            return;
                        }
                    }
                    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                    {
                        failedChecks++;
                        Logger.LogWarning(ex, "Registration call status check failed ({Count}).", failedChecks);
                    }
                }

                ViewState.Status = ConfirmationStatus.Failed;
                ViewState.RaiseChanged();
            }
            catch (OperationCanceledException)
            {
                // the page is closed or the confirmation is started again
            }
        }

        private void CancelPolling()
        {
            _pollingCts?.Cancel();
            _pollingCts?.Dispose();
            _pollingCts = null;
        }
    }
}
