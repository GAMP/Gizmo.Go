using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Previous and next buttons with the position between them ("1 / 5").
    /// </summary>
    public partial class GoPager : ComponentBase
    {
        [Parameter]
        public int Index { get; set; }

        [Parameter]
        public EventCallback<int> IndexChanged { get; set; }

        /// <summary>
        /// Gets or sets the number of items; the position is hidden while it is 0.
        /// </summary>
        [Parameter]
        public int Count { get; set; }

        [Parameter]
        public string? PreviousLabel { get; set; }

        [Parameter]
        public string? NextLabel { get; set; }
    }
}
