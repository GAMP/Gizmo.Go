using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.UI.View.States.Pages;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Hosts of the club by host group, with the price of the session.
    /// </summary>
    public partial class BookingHostList : ComponentBase
    {
        [Parameter, EditorRequired]
        public BookingViewState State { get; set; } = null!;

        /// <summary>
        /// Gets or sets the host groups to show.
        /// </summary>
        [Parameter, EditorRequired]
        public IReadOnlyList<BookingHostGroup> Groups { get; set; } = [];
    }
}
