using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Bottom sheet, the root of a dialog component. The dialog host darkens the page and handles a tap outside.
    /// </summary>
    public partial class GoSheet : ComponentBase
    {
        private readonly string _titleId = $"go-sheet-{Guid.NewGuid():N}";

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        [EditorRequired]
        public string Title { get; set; } = string.Empty;

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public RenderFragment? Actions { get; set; }

        /// <summary>
        /// Gets or sets the close action; without it there is no close button.
        /// </summary>
        [Parameter]
        public EventCallback OnClose { get; set; }
    }
}
