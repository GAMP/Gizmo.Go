using Gizmo.Go.UI.View.Services.Pages.Registration;
using Gizmo.Go.UI.View.States.Pages.Registration;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Pages.Registration
{
    public partial class UserRegistrationCall : ComponentBase, IDisposable
    {
        [Inject]
        private UserRegistrationCallViewState UserRegistrationCallViewState { get; set; } = null!;

        [Inject]
        private UserRegistrationCallViewService UserRegistrationCallViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        protected override void OnInitialized()
        {
            this.SubscribeChange(UserRegistrationCallViewState);
            base.OnInitialized();
        }

        public void Dispose()
        {
            this.UnsubscribeChange(UserRegistrationCallViewState);
        }

        private Task CallAsync() => UserRegistrationCallViewService.CallAsync();

        private void ShowInstruction() => UserRegistrationCallViewService.ShowInstruction();

        private Task ContinueAsync() => UserRegistrationCallViewService.ContinueAsync();

        private Task RetryAsync() => UserRegistrationCallViewService.RetryAsync();

        private Task RequestCodeAsync() => UserRegistrationCallViewService.RequestCodeAsync();

        private Task NavigateBackAsync() => UserRegistrationCallViewService.NavigateBackAsync();
    }
}
