using Gizmo.Go.Core.Models.Registration;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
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
    /// First step of the registration: the method and the agreements. The index route starts a new attempt, the
    /// providers route keeps what the user has chosen. The agreement page works with the same state.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.RegistrationIndexRoute)]
    [Route(NavigationHelper.RegistrationProvidersRoute)]
    public sealed class UserRegistrationProvidersViewService : ViewStateServiceBase<UserRegistrationProvidersViewState>
    {
        public UserRegistrationProvidersViewService(
            UserRegistrationProvidersViewState viewState,
            ILogger<UserRegistrationProvidersViewService> logger,
            IServiceProvider serviceProvider,
            IUserRegistrationService registrationService,
            IRegistrationSessionService registrationSession,
            ILocalizationService localizationService) : base(viewState, logger, serviceProvider)
        {
            _registrationService = registrationService;
            _registrationSession = registrationSession;
            _localizationService = localizationService;
        }

        private readonly IUserRegistrationService _registrationService;
        private readonly IRegistrationSessionService _registrationSession;
        private readonly ILocalizationService _localizationService;

        public void SelectProvider(int methodId)
        {
            var provider = ViewState.Providers.FirstOrDefault(p => p.MethodId == methodId);
            if (provider is null)
                return;

            _registrationSession.SetSelectedProvider(provider);

            ViewState.SelectedMethodId = methodId;
            ViewState.ErrorMessage = null;
            ViewState.RaiseChanged();
        }

        public void SetAgreementAccepted(int agreementId, bool isAccepted)
        {
            var accepted = ViewState.AcceptedAgreementIds.ToHashSet();

            if (isAccepted)
                accepted.Add(agreementId);
            else
                accepted.Remove(agreementId);

            ViewState.AcceptedAgreementIds = accepted;
            SaveAgreementChoices();
            ViewState.RaiseChanged();
        }

        public Task ContinueAsync()
        {
            var provider = ViewState.Providers.FirstOrDefault(p => p.MethodId == ViewState.SelectedMethodId);
            if (provider is null || !ViewState.CanContinue)
                return Task.CompletedTask;

            _registrationSession.SetSelectedProvider(provider);
            SaveAgreementChoices();

            NavigationService.NavigateTo(provider.IsRedirect()
                ? NavigationHelper.RegistrationRedirectRoute
                : provider.IsEmail()
                    ? NavigationHelper.RegistrationEmailRoute
                    : NavigationHelper.RegistrationPhoneRoute);

            return Task.CompletedTask;
        }

        public Task ReloadAsync() => LoadAsync(default);

        public Task NavigateToAgreementAsync(int agreementId)
        {
            NavigationService.NavigateTo(NavigationHelper.GetRegistrationAgreementRoute(agreementId));
            return Task.CompletedTask;
        }

        public Task NavigateToProvidersAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.RegistrationProvidersRoute);
            return Task.CompletedTask;
        }

        public Task NavigateToLoginAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.LoginPage);
            return Task.CompletedTask;
        }

        protected override async Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            var path = new Uri(NavigationService.GetUri()).AbsolutePath.TrimEnd('/');

            if (path.EndsWith(NavigationHelper.RegistrationIndexRoute, StringComparison.OrdinalIgnoreCase))
            {
                _registrationSession.Clear();
                ViewState.IsLoaded = false;
            }

            ViewState.ErrorMessage = null;
            ViewState.RaiseChanged();

            await LoadAsync(cancellationToken);
        }

        private async Task LoadAsync(CancellationToken cancellationToken)
        {
            ViewState.HasLoadError = false;
            ViewState.RaiseChanged();

            try
            {
                var providers = await _registrationService.GetMethodsAsync(cancellationToken);
                var agreements = await _registrationService.GetAgreementsAsync(cancellationToken);
                _registrationSession.SetRequiredUserInfo(await _registrationService.GetRequiredUserInfoAsync(cancellationToken));

                ShowProviders(providers);

                ViewState.Agreements = agreements;
                ViewState.AcceptedAgreementIds = _registrationSession.AgreementChoices
                    .Where(c => c.AcceptState == GoUserAgreementAcceptState.Accepted && agreements.Any(a => a.Id == c.AgreementId))
                    .Select(c => c.AgreementId)
                    .ToHashSet();
                ViewState.IsLoaded = true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                Logger.LogError(ex, "Failed to load the registration methods.");
                ViewState.IsLoaded = false;
                ViewState.HasLoadError = true;
            }

            ViewState.RaiseChanged();
        }

        private void ShowProviders(IReadOnlyList<RegistrationProvider> all)
        {
            if (_registrationSession.FailedProviderChannelGuid is { } failedChannelGuid)
            {
                var failedName = _registrationSession.SelectedProvider is { } selected && selected.ChannelGuid == failedChannelGuid && selected.IsRedirect()
                    ? selected.Name
                    : null;

                ViewState.ErrorMessage = failedName is null
                    ? _localizationService.GetString(nameof(Autogenerated.Resources.GO_REGISTRATION_METHOD_FAILED))
                    : _localizationService.GetString(nameof(Autogenerated.Resources.GO_REGISTRATION_REDIRECT_METHOD_FAILED), failedName);

                _registrationSession.SetFailedProviderChannelGuid(null);
                _registrationSession.SetShowAllProviders(true);
            }

            // the call is offered on the phone page next to the code; without a code method it is a method of its own
            var visible = all.Any(p => p.IsPhoneCode())
                ? all.Where(p => !p.IsCall()).ToList()
                : all;

            var primary = visible.Where(p => p.IsPrimary).ToList();

            ViewState.Providers = _registrationSession.ShowAllProviders || primary.Count == 0 ? visible : primary;

            var selectedMethodId = _registrationSession.SelectedProvider?.MethodId;
            ViewState.SelectedMethodId = ViewState.Providers.Any(p => p.MethodId == selectedMethodId) ? selectedMethodId : null;
        }

        private void SaveAgreementChoices() =>
            _registrationSession.SetAgreementChoices(ViewState.Agreements.Select(a => new RegistrationAgreementChoice
            {
                AgreementId = a.Id,
                AcceptState = ViewState.AcceptedAgreementIds.Contains(a.Id)
                    ? GoUserAgreementAcceptState.Accepted
                    : a.IsRejectable ? GoUserAgreementAcceptState.Rejected : GoUserAgreementAcceptState.None
            }));
    }
}
