using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Top bar of a screen: back button, title and optional content on the right.
    /// </summary>
    public partial class GoHeader : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the title shown after the heading of the page is scrolled away; the page marks its heading with
        /// "gizmoGoScroll.bindHeading".
        /// </summary>
        [Parameter]
        public string? ScrolledTitle { get; set; }

        /// <summary>
        /// Gets or sets the back action; without it there is no button.
        /// </summary>
        [Parameter]
        public EventCallback OnBack { get; set; }

        [Parameter]
        public RenderFragment? Actions { get; set; }
    }
}
