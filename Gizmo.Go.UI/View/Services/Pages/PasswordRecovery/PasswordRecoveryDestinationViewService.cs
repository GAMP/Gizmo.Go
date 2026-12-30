using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Gizmo.Go.Core.Models.PasswordRecovery;
using Gizmo.Go.Core.Services;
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
    [Route(NavigationHelper.PasswordRecoveryDestinationRoute)]
    public sealed class PasswordRecoveryDestinationViewService : ValidatingViewStateServiceBase<PasswordRecoveryDestinationViewState>
    {
        private const int USERNAME_MAX_LENGTH = 30;
        private const int EMAIL_MAX_LENGTH = 254;

        private static readonly FileInvalidCharactersValidationAttribute _usernameValidation = new();
        private static readonly EmailNullEmptyValidationAttribute _emailValidation = new();

        private readonly IPasswordRecoveryService _passwordRecoveryService;
        private readonly IPasswordRecoverySessionService _session;
        private readonly ILocalizationService _localizationService;
        private readonly IPhoneValidationService _phoneValidationService;

        public PasswordRecoveryDestinationViewService(
            PasswordRecoveryDestinationViewState viewState,
            ILogger<PasswordRecoveryDestinationViewService> logger,
            IServiceProvider serviceProvider,
            IPasswordRecoveryService passwordRecoveryService,
            IPasswordRecoverySessionService session,
            ILocalizationService localizationService,
            IPhoneValidationService phoneValidationService,
            IAuthOptionsService authOptionsService) : base(viewState, logger, serviceProvider)
        {
            _passwordRecoveryService = passwordRecoveryService;
            _session = session;
            _localizationService = localizationService;
            _phoneValidationService = phoneValidationService;
            _authOptionsService = authOptionsService;
        }

        private readonly IAuthOptionsService _authOptionsService;

        public int MatchValueMaxLength => ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.Email
            ? EMAIL_MAX_LENGTH
            : USERNAME_MAX_LENGTH;

        public void SetMatchValue(string? value)
        {
            ViewState.MatchValue = value ?? string.Empty;
            ClearResult();
            ValidateProperty(() => ViewState.MatchValue);
        }

        public void SetCountry(string? value)
        {
            ViewState.Country = value;
            ValidateProperty(() => ViewState.Country);
        }

        public void SetRegionCode(string? value)
        {
            ViewState.RegionCode = value;
            ClearResult();
            ValidateProperty(() => ViewState.MobilePhone);
        }

        public void SetMobilePhone(string? value)
        {
            ViewState.MobilePhone = value;
            ClearResult();
            ViewState.PhoneE164 = null;
            ValidateProperty(() => ViewState.MobilePhone);
        }

        public async Task SubmitAsync()
        {
            if (ViewState.IsLoading)
                return;

            if (_session.IdentifierKind is null)
            {
                NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryKindRoute);
                return;
            }

            var identifierKind = _session.IdentifierKind.Value;

            ViewState.IsLoading = true;
            ClearResult();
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
                var matchValue = GetNormalizedMatchValue();

                var methods = await _passwordRecoveryService.GetMethodsAsync(identifierKind, matchValue);

                _session.SetMatchValue(matchValue, identifierKind);
                _session.SetAvailableMethods(methods);

                // the server answers an unknown account and an account without usable methods alike
                if (methods.Count == 0)
                {
                    ShowNotFound();
                    return;
                }

                if (PasswordRecoveryViewState.GetInitialProviders(methods) is not [var provider])
                {
                    NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryRoute);
                    return;
                }

                // there is nothing to choose from: the recovery starts at once
                switch (await PasswordRecoveryStartOutcome.StartAsync(_passwordRecoveryService, _session, _localizationService, provider, identifierKind))
                {
                    case PasswordRecoveryStartOutcome.Result.Started:
                        NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryConfirmationRoute);
                        break;

                    case PasswordRecoveryStartOutcome.Result.Failed { IsUserNotFound: true }:
                        ShowNotFound();
                        break;

                    // the other methods are offered with the failure text
                    case PasswordRecoveryStartOutcome.Result.Failed when methods.Count > 1:
                        _session.SetFailedProviderChannelGuid(provider.ChannelGuid);
                        NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryRoute);
                        break;

                    case PasswordRecoveryStartOutcome.Result.Failed failed:
                        ViewState.ErrorMessage = failed.Message;
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Password recovery destination discovery error.");
                ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
            }
            finally
            {
                ViewState.IsLoading = false;
                ViewState.RaiseChanged();
            }
        }

        public Task NavigateBackAsync()
        {
            NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryKindRoute);
            return Task.CompletedTask;
        }

        protected override async Task OnNavigatedIn(NavigationParameters navigationParameters, CancellationToken cancellationToken = default)
        {
            if (_session.IdentifierKind is null)
            {
                NavigationService.NavigateTo(NavigationHelper.PasswordRecoveryKindRoute);
                return;
            }

            ViewState.IdentifierKind = _session.IdentifierKind.Value;
            ClearInputState();
            ViewState.IsLoading = false;
            ClearResult();
            ResetValidationState();

            if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone)
            {
                ViewState.DefaultPhoneRegionCode = (await _authOptionsService.GetAsync(cancellationToken))?.CountryCode;
                ViewState.Countries = await _phoneValidationService.GetCountriesAsync(cancellationToken);

                if (ViewState.Countries.Count == 0)
                {
                    ViewState.ErrorMessage = _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED));
                }
            }

            ViewState.RaiseChanged();
        }

        private void ShowNotFound()
        {
            ViewState.IsNotFound = true;
            ViewState.ErrorMessage = _localizationService.GetString(ViewState.IdentifierKind switch
            {
                PasswordRecoveryIdentifierKind.MobilePhone => nameof(Autogenerated.Resources.GO_PASSWORD_RECOVERY_NOT_FOUND_PHONE),
                PasswordRecoveryIdentifierKind.Email => nameof(Autogenerated.Resources.GO_PASSWORD_RECOVERY_NOT_FOUND_EMAIL),
                _ => nameof(Autogenerated.Resources.GO_PASSWORD_RECOVERY_NOT_FOUND_USERNAME)
            });
        }

        private void ClearResult()
        {
            ViewState.IsNotFound = false;
            ViewState.ErrorMessage = null;
        }

        private void ClearInputState()
        {
            ViewState.MatchValue = string.Empty;
            ViewState.Country = null;
            ViewState.RegionCode = null;
            ViewState.MobilePhone = null;
            ViewState.PhoneE164 = null;
        }

        protected override void OnValidate(FieldIdentifier fieldIdentifier, ValidationTrigger validationTrigger)
        {
            if (ViewState.IdentifierKind is PasswordRecoveryIdentifierKind.Username or PasswordRecoveryIdentifierKind.Email)
            {
                if (fieldIdentifier.FieldEquals(() => ViewState.MatchValue))
                {
                    if (string.IsNullOrEmpty(ViewState.MatchValue))
                    {
                        AddError(() => ViewState.MatchValue, _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_VE_REQUIRED_FIELD)));
                        return;
                    }

                    if (ViewState.MatchValue.Length > MatchValueMaxLength)
                    {
                        AddError(
                            () => ViewState.MatchValue,
                            _localizationService.GetString(
                                nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_VE_MAX_LENGTH),
                                nameof(ViewState.MatchValue),
                                MatchValueMaxLength));
                    }

                    if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.Username)
                    {
                        if (ViewState.MatchValue.Any(char.IsWhiteSpace))
                        {
                            AddError(
                                () => ViewState.MatchValue,
                                _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_REGISTRATION_VE_WHITE_SPACE_NOT_ALLOWED)));
                        }

                        if (!_usernameValidation.IsValid(ViewState.MatchValue))
                        {
                            AddError(
                                () => ViewState.MatchValue,
                                _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_VE_INVALID_FIELD)));
                        }
                    }
                    else if (!_emailValidation.IsValid(ViewState.MatchValue))
                    {
                        AddError(
                            () => ViewState.MatchValue,
                            _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_REGISTRATION_VE_EMAIL_INVALID)));
                    }
                }
            }
            else if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone)
            {
                if (fieldIdentifier.FieldEquals(() => ViewState.Country))
                {
                    if (string.IsNullOrEmpty(ViewState.Country))
                        AddError(() => ViewState.Country, _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_VE_REQUIRED_FIELD)));
                    else
                        ClearError(() => ViewState.Country);
                }

                if (fieldIdentifier.FieldEquals(() => ViewState.RegionCode))
                {
                    if (string.IsNullOrEmpty(ViewState.RegionCode))
                        AddError(() => ViewState.RegionCode, _localizationService.GetString(nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_VE_REQUIRED_FIELD)));
                    else
                        ClearError(() => ViewState.RegionCode);
                }
            }
        }

        protected override async Task<IEnumerable<string>> OnValidateAsync(FieldIdentifier fieldIdentifier, ValidationTrigger validationTrigger, CancellationToken cancellationToken = default)
        {
            if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone &&
                fieldIdentifier.FieldEquals(() => ViewState.MobilePhone) &&
                !string.IsNullOrEmpty(ViewState.MobilePhone))
            {
                if (string.IsNullOrEmpty(ViewState.RegionCode))
                    return new string[] { _localizationService.GetString("GO_REGISTRATION_VE_SELECT_COUNTRY") };

                var formatResult = await _phoneValidationService.ValidateAsync(ViewState.MobilePhone, ViewState.RegionCode, cancellationToken);
                if (!formatResult.IsValid)
                    return new string[] { _localizationService.GetString(formatResult.ErrorKey ?? nameof(Gizmo.Go.UI.Autogenerated.Resources.GO_GEN_AN_ERROR_HAS_OCCURRED)) };

                ViewState.PhoneE164 = formatResult.E164;
                return Array.Empty<string>();
            }

            return await base.OnValidateAsync(fieldIdentifier, validationTrigger, cancellationToken);
        }

        protected override AsyncValidatedDetermineResult OnDetermineIsAsyncPropertiesValidated()
        {
            if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone)
            {
                if (IsAsyncValidated(() => ViewState.MobilePhone))
                    return AsyncValidatedDetermineResult.DefaultTrue;
                return base.OnDetermineIsAsyncPropertiesValidated();
            }
            return AsyncValidatedDetermineResult.DefaultTrue;
        }

        private string GetNormalizedMatchValue()
        {
            if (ViewState.IdentifierKind == PasswordRecoveryIdentifierKind.MobilePhone)
            {
                var e164 = ViewState.PhoneE164;
                if (!string.IsNullOrEmpty(e164))
                    return e164.StartsWith("+") ? e164[1..] : e164;
            }
            return ViewState.MatchValue;
        }
    }
}
