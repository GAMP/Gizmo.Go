using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// Photo of a club in the size of its container; an icon when there is no photo or it did not load.
    /// </summary>
    public partial class ClubPhoto : ComponentBase
    {
        private string? _failedUrl;

        [Parameter]
        public string? Url { get; set; }
    }
}
