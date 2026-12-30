using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Legend of the PC selection: free, selected and busy hosts.
    /// </summary>
    public partial class BookingLegend : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;
    }
}
