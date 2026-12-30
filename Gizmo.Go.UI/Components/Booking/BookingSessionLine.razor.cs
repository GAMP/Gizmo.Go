using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.View.States.Pages;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Club and session of the booking in one line under the header.
    /// </summary>
    public partial class BookingSessionLine : ComponentBase
    {
        [Parameter, EditorRequired]
        public BookingViewState State { get; set; } = null!;

        private static string Format(DateTime time) =>
            $"{BookingTimeHelper.FormatDate(DateOnly.FromDateTime(time))}, {BookingTimeHelper.FormatTime(TimeOnly.FromDateTime(time))}";
    }
}
