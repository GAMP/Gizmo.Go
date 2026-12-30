using Gizmo.Go.UI.View.Services.Pages.Registration;
using Gizmo.Go.UI.View.States.Pages.Registration;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Gizmo.Go.UI.Pages.Registration
{
    public partial class UserRegistrationPhone : ComponentBase, IDisposable
    {
        [Inject]
        private UserRegistrationPhoneViewState UserRegistrationPhoneViewState { get; set; } = null!;

        [Inject]
        private UserRegistrationPhoneViewService UserRegistrationPhoneViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        protected override void OnInitialized()
        {
            this.SubscribeChange(UserRegistrationPhoneViewState);
            base.OnInitialized();
        }

        private string? Error =>
            UserRegistrationPhoneViewService.EditContext
                .GetValidationMessages(FieldIdentifier.Create(() => UserRegistrationPhoneViewState.MobilePhone))
                .FirstOrDefault() ?? UserRegistrationPhoneViewState.ErrorMessage;

        private bool CanSubmit =>
            UserRegistrationPhoneViewState.IsValid == true && !string.IsNullOrEmpty(UserRegistrationPhoneViewState.MobilePhone);

        private Task OnRegionCodeChanged(string regionCode)
        {
            var country = UserRegistrationPhoneViewState.Countries.FirstOrDefault(c => string.Equals(c.RegionCode, regionCode, StringComparison.OrdinalIgnoreCase));

            if (country is null)
            {
                UserRegistrationPhoneViewService.SetCountry(null);
                UserRegistrationPhoneViewService.SetRegionCode(null);
                UserRegistrationPhoneViewService.SetMobilePhone(null);
            }
            else
            {
                UserRegistrationPhoneViewService.SetCountry(country.CountryName);
                UserRegistrationPhoneViewService.SetRegionCode(country.RegionCode);
            }

            return Task.CompletedTask;
        }

        private Task OnPhoneValueChanged(string value)
        {
            UserRegistrationPhoneViewService.SetMobilePhone(value);
            return Task.CompletedTask;
        }

        private async Task SubmitAsync() => await UserRegistrationPhoneViewService.SubmitAsync();

        private async Task SubmitByCallAsync() => await UserRegistrationPhoneViewService.SubmitByCallAsync();

        private async Task NavigateBack() => await UserRegistrationPhoneViewService.NavigateBackAsync();

        private async Task NavigateToAlternative() => await UserRegistrationPhoneViewService.NavigateToAlternativeAsync();

        public void Dispose()
        {
            this.UnsubscribeChange(UserRegistrationPhoneViewState);
        }
    }
}
