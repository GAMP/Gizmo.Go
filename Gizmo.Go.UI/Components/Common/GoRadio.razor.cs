using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// One option of a single choice list.
    /// </summary>
    public partial class GoRadio : ComponentBase
    {
        /// <summary>
        /// Gets or sets the group name, the same for all options of the list.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public string Name { get; set; } = string.Empty;

        [Parameter]
        public bool Checked { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public EventCallback OnSelect { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }
    }
}
