using Gizmo.Go.Core.Models.Branch;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Club of a booking: photo, name and address.
    /// </summary>
    public partial class BookingClub : ComponentBase
    {
        [Parameter, EditorRequired]
        public Branch Club { get; set; } = null!;
    }
}
