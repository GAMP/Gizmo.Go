using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Checkbox with its text.
    /// </summary>
    public partial class GoCheckbox : ComponentBase
    {
        [Parameter]
        public bool Value { get; set; }

        [Parameter]
        public EventCallback<bool> ValueChanged { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// Gets or sets the name for screen readers when there is no text.
        /// </summary>
        [Parameter]
        public string? AriaLabel { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        private Task OnChangeAsync(ChangeEventArgs args) => ValueChanged.InvokeAsync(args.Value is true);
    }
}
