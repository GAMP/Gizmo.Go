using Gizmo.Go.Core.Models.Branch;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// "Open" or "Closed"; nothing for a club without business hours.
    /// </summary>
    public partial class ClubState : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter, EditorRequired]
        public Branch Club { get; set; } = null!;
    }
}
