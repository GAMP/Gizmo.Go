using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Frame of an input: label, optional action on the right and the error text. The content is a native input with
    /// the class "go-field__input" inside "go-field__box", or the phone field.
    /// </summary>
    public partial class GoField : ComponentBase
    {
        [Parameter]
        [EditorRequired]
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the id of the input.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public string For { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the content at the right end of the label row.
        /// </summary>
        [Parameter]
        public RenderFragment? Action { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public string? Error { get; set; }

        /// <summary>
        /// Gets or sets whether the input has the error border. By default it follows <see cref="Error"/>; set it when
        /// the text is about the whole form and not about this input.
        /// </summary>
        [Parameter]
        public bool? IsInvalid { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        private bool HasInvalidBorder => IsInvalid ?? !string.IsNullOrEmpty(Error);

        /// <summary>
        /// Gets the id of the error text, for aria-describedby of the input.
        /// </summary>
        public static string GetErrorId(string inputId) => $"{inputId}-error";
    }
}
