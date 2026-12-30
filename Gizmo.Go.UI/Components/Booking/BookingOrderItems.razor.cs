using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Composition of the order: hosts, service fee and total. Closed until the user opens it.
    /// </summary>
    public partial class BookingOrderItems : ComponentBase
    {
        private bool _isExpanded;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter, EditorRequired]
        public BookingViewState State { get; set; } = null!;

        private void Toggle() => _isExpanded = !_isExpanded;
    }
}
