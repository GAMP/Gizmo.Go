using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// Field of a new password with the visibility button.
    /// </summary>
    public partial class PasswordField : ComponentBase
    {
        private bool _isVisible;

        [Parameter]
        [EditorRequired]
        public string Id { get; set; } = string.Empty;

        [Parameter]
        [EditorRequired]
        public string Label { get; set; } = string.Empty;

        [Parameter]
        public string Value { get; set; } = string.Empty;

        [Parameter]
        public EventCallback<string> ValueChanged { get; set; }

        [Parameter]
        public string? Error { get; set; }

        [Parameter]
        public bool? IsInvalid { get; set; }

        [Parameter]
        public bool Disabled { get; set; }
    }
}
