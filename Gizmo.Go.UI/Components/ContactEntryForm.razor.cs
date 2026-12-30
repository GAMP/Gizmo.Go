using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// Contact entry step shared by registration (phone, email) and password recovery (phone, email, nickname):
    /// a text, one field, the submit button and the links under it.
    /// </summary>
    public partial class ContactEntryForm : ComponentBase
    {
        [Inject] private ILocalizationService LocalizationService { get; set; } = null!;

        /// <summary>
        /// Text above the field.
        /// </summary>
        [Parameter] public string? Text { get; set; }

        /// <summary>
        /// Edit context of the page view service.
        /// </summary>
        [Parameter, EditorRequired] public EditContext EditContext { get; set; } = null!;

        [Parameter] public RenderFragment? Field { get; set; }

        [Parameter] public string SubmitText { get; set; } = string.Empty;
        [Parameter] public bool SubmitDisabled { get; set; }
        [Parameter] public bool IsLoading { get; set; }
        [Parameter] public EventCallback OnSubmit { get; set; }

        /// <summary>
        /// Links between the submit button and "Choose another method".
        /// </summary>
        [Parameter] public RenderFragment? Actions { get; set; }

        /// <summary>
        /// Shows "Choose another method".
        /// </summary>
        [Parameter] public EventCallback OnAlternative { get; set; }

        // the Enter key submits the form as the button does
        private Task SubmitAsync() => SubmitDisabled || IsLoading ? Task.CompletedTask : OnSubmit.InvokeAsync();
    }
}
