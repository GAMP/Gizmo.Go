using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Handle of a bottom sheet: a swipe up expands the sheet, a swipe down collapses it, a tap switches between both.
    /// </summary>
    public partial class GoSheetHandle : ComponentBase
    {
        private const double SwipeDistance = 24;

        private double? _startY;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public bool IsExpanded { get; set; }

        [Parameter]
        public EventCallback OnExpand { get; set; }

        /// <summary>
        /// Raised by a swipe down (also when the sheet is not expanded) and by a tap on an expanded sheet.
        /// </summary>
        [Parameter]
        public EventCallback OnCollapse { get; set; }

        private void OnPointerDown(PointerEventArgs e) => _startY = e.ClientY;

        private Task OnPointerUpAsync(PointerEventArgs e)
        {
            if (_startY is not { } startY)
                return Task.CompletedTask;

            _startY = null;

            return (e.ClientY - startY) switch
            {
                > SwipeDistance => OnCollapse.InvokeAsync(),
                < -SwipeDistance => OnExpand.InvokeAsync(),
                _ => ToggleAsync(),
            };
        }

        private Task OnClickAsync(MouseEventArgs e) => e.Detail == 0 ? ToggleAsync() : Task.CompletedTask;

        private Task ToggleAsync() => IsExpanded ? OnCollapse.InvokeAsync() : OnExpand.InvokeAsync();
    }
}
