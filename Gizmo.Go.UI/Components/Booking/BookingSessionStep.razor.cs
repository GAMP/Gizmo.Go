using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.View.Services.Pages;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Date, start time and duration of the session as wheels, with the end of the session.
    /// </summary>
    public partial class BookingSessionStep : ComponentBase
    {
        [Inject]
        private BookingViewService Service { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter, EditorRequired]
        public BookingViewState State { get; set; } = null!;

        private IReadOnlyList<int> Hours => State.Slots.Select(slot => slot.Hour).Distinct().ToList();

        // the start times of the chosen hour
        private IReadOnlyList<TimeOnly> HourSlots => State.Slots.Where(slot => slot.Hour == State.StartTime?.Hour).ToList();

        private DateOnly ClubToday => BookingTimeHelper.GetClubToday(State.Club.Value!.Branch);

        private static int IndexOf<T>(IReadOnlyList<T> items, T? value) where T : struct
        {
            for (var index = 0; index < items.Count; index++)
            {
                if (items[index].Equals(value))
                    return index;
            }

            return 0;
        }
    }
}
