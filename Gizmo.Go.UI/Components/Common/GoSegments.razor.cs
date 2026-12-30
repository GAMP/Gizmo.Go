using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Switch between a few views of one screen.
    /// </summary>
    public partial class GoSegments<TValue> : ComponentBase
    {
        [Parameter]
        [EditorRequired]
        public IReadOnlyList<GoSegment<TValue>> Items { get; set; } = [];

        [Parameter]
        public TValue? Value { get; set; }

        [Parameter]
        public EventCallback<TValue> ValueChanged { get; set; }

        [Parameter]
        public string? AriaLabel { get; set; }

        private bool IsActive(GoSegment<TValue> item) => EqualityComparer<TValue?>.Default.Equals(item.Value, Value);

        private async Task SelectAsync(GoSegment<TValue> item)
        {
            if (!IsActive(item))
                await ValueChanged.InvokeAsync(item.Value);
        }
    }
}
