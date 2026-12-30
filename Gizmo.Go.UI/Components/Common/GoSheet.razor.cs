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

        private bool _isExpanded;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        [EditorRequired]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the icon before the title.
        /// </summary>
        [Parameter]
        public RenderFragment? Icon { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public RenderFragment? Actions { get; set; }

        /// <summary>
        /// Gets or sets whether the sheet has a handle: it opens the sheet to the full height and closes it with a swipe.
        /// </summary>
        [Parameter]
        public bool HasHandle { get; set; }

        /// <summary>
        /// Gets or sets whether the height does not follow the content (a sheet that pages through its content).
        /// </summary>
        [Parameter]
        public bool IsFixedHeight { get; set; }

        /// <summary>
        /// Gets or sets whether the title reports a problem.
        /// </summary>
        [Parameter]
        public bool IsError { get; set; }

        /// <summary>
        /// Gets or sets the close action; without it there is no close button.
        /// </summary>
        [Parameter]
        public EventCallback OnClose { get; set; }

        private void Expand() => _isExpanded = true;

        private async Task CollapseAsync()
        {
            if (_isExpanded)
                _isExpanded = false;
            else
                await OnClose.InvokeAsync();
        }
    }
}
