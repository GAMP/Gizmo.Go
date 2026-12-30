using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Line icon in the text colour of its container.
    /// </summary>
    public partial class GoIcon : ComponentBase
    {
        [Parameter]
        [EditorRequired]
        public GoIconKind Kind { get; set; }

        [Parameter]
        public int Size { get; set; } = 20;
    }
}
