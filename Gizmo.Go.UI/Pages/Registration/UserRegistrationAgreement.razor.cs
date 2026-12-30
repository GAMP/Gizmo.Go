using Gizmo.Go.Core.Models.Registration;
using Gizmo.Go.UI.View.Services.Pages.Registration;
using Gizmo.Go.UI.View.States.Pages.Registration;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Pages.Registration
{
    /// <summary>
    /// Text of one agreement of the method step; works with the state of that step.
    /// </summary>
    public partial class UserRegistrationAgreement : ComponentBase
    {
        [Inject]
        private UserRegistrationProvidersViewState State { get; set; } = null!;

        [Inject]
        private UserRegistrationProvidersViewService UserRegistrationProvidersViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public int Id { get; set; }

        private RegistrationAgreement? Agreement => State.Agreements.FirstOrDefault(a => a.Id == Id);

        private bool IsAccepted => State.AcceptedAgreementIds.Contains(Id);

        protected override async Task OnInitializedAsync()
        {
            // a direct entry (a reload of the page) has no agreements yet
            if (Agreement is null)
                await CloseAsync();
        }

        private Task AcceptAsync()
        {
            UserRegistrationProvidersViewService.SetAgreementAccepted(Id, true);
            return CloseAsync();
        }

        private Task CloseAsync() => UserRegistrationProvidersViewService.NavigateToProvidersAsync();
    }
}
