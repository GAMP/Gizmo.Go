using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Button of the application. It fills the width of its container.
    /// </summary>
    public partial class GoButton : ComponentBase
    {
        private bool _isRunning;

        [Parameter]
        public GoButtonVariant Variant { get; set; } = GoButtonVariant.Primary;

        [Parameter]
        public GoButtonSize Size { get; set; } = GoButtonSize.Large;

        [Parameter]
        public RenderFragment? Icon { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// Gets or sets whether the action is in progress: the button keeps its color, shows <see cref="LoadingText"/>
        /// and ignores clicks.
        /// </summary>
        [Parameter]
        public bool IsLoading { get; set; }

        [Parameter]
        public string? LoadingText { get; set; }

        [Parameter]
        public string Type { get; set; } = "button";

        [Parameter]
        public string? AriaLabel { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        private string VariantClass => Variant switch
        {
            GoButtonVariant.Control => "go-button--control",
            GoButtonVariant.AccentMuted => "go-button--accent-muted",
            GoButtonVariant.Danger => "go-button--danger",
            GoButtonVariant.Text => "go-button--text",
            _ => "go-button--primary",
        };

        private async Task ClickAsync(MouseEventArgs args)
        {
            // a second tap while the first one is still handled is dropped
            if (Disabled || IsLoading || _isRunning)
                return;

            _isRunning = true;

            try
            {
                await OnClick.InvokeAsync(args);
            }
            finally
            {
                _isRunning = false;
            }
        }
    }
}
