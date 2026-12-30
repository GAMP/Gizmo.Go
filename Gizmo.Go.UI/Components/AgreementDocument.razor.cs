using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// Full screen text of an agreement with the actions at the bottom.
    /// </summary>
    public partial class AgreementDocument : ComponentBase
    {
        [Parameter]
        [EditorRequired]
        public string Title { get; set; } = string.Empty;

        [Parameter]
        public string? Html { get; set; }

        [Parameter]
        public EventCallback OnBack { get; set; }

        [Parameter]
        public RenderFragment? Actions { get; set; }
    }
}
