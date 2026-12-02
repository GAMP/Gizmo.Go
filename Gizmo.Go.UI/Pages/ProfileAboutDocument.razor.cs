using Gizmo.Go.UI.Helpers;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Pages
{
    public partial class ProfileAboutDocument : ComponentBase
    {
        [Inject]
        private NavigationService NavigationService { get; set; } = null!;

        [Parameter]
        public int Id { get; set; }

        protected override void OnInitialized() =>
            NavigationService.NavigateTo(NavigationHelper.ProfileAboutRoute, new NavigationOptions { ReplaceHistoryEntry = true });
    }
}
